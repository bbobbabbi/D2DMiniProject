using UnityEngine;

// 한 마리의 적이 박자에 맞춰 이동하고, 도착 판정과 시각 변화를 관리합니다.
public sealed class BeatEnemy : MonoBehaviour
{
    // 적 처리 결과와 공용 이펙트 호출을 게임 컨트롤러로 돌려보냅니다.
    private BeatPrototypeController controller;
    // 적이 최종적으로 도착해야 하는 플레이어 위치입니다.
    private Vector3 target;
    // 박자마다 도착해야 하는 중간 지점입니다. 0은 시작점, 마지막은 플레이어 앞입니다.
    private Vector3[] beatStepPoints;
    // 프레임 시간 대신 오디오 DSP 시간을 써서 음악 클럭과 움직임을 맞춥니다.
    private double spawnDsp;
    private double arrivalDsp;
    private float secondsPerBeat;
    // 한 박자 안에서 실제로 이동하는 구간 비율입니다. 작을수록 멈췄다가 빠르게 움직입니다.
    private float beatStepMovePortion;
    private float missWindowSeconds;
    private int travelBeats;
    // 접근이 진행될수록 같은 색상의 채도만 올립니다.
    private Color hueColor;
    private float startSaturation;
    private float endSaturation;
    private Color currentColor = Color.white;
    // 매 프레임 새 머티리얼을 만들지 않도록 렌더러와 프로퍼티 블록을 캐싱합니다.
    private Renderer enemyRenderer;
    private MaterialPropertyBlock propertyBlock;
    // 접근 경고 빛 이펙트가 중복 실행되지 않게 막습니다.
    private bool approachLightShown;

    // 히트박스 방향과 적 방향을 비교할 때 사용합니다.
    public BeatDirection Direction { get; private set; }
    public bool IsConsumed { get; private set; }
    // 타이밍 판정의 기준이 되는 도착 DSP 시각입니다.
    public double ArrivalDsp => arrivalDsp;
    // 2박자 적은 크기와 피드백을 다르게 주기 위해 외부에 공개합니다.
    public int TravelBeats => travelBeats;
    // 타격 파편 이펙트가 현재 적 색상을 이어받도록 공개합니다.
    public Color CurrentColor => currentColor;

    public void Initialize(
        BeatPrototypeController owner,
        BeatDirection direction,
        Vector3 startPosition,
        Vector3 targetPosition,
        double spawnTimeDsp,
        double arrivalTimeDsp,
        float beatSeconds,
        int beatSteps,
        float movePortionPerBeat,
        float distancePower,
        Color visualHueColor,
        float visualStartSaturation,
        float visualEndSaturation,
        float missWindow)
    {
        // 스폰 시점에 컨트롤러가 계산한 이동, 색상, 판정 값을 한 번에 받습니다.
        controller = owner;
        Direction = direction;
        target = targetPosition;
        spawnDsp = spawnTimeDsp;
        arrivalDsp = arrivalTimeDsp;
        secondsPerBeat = Mathf.Max(0.001f, beatSeconds);
        beatStepMovePortion = Mathf.Clamp(movePortionPerBeat, 0.05f, 1f);
        missWindowSeconds = missWindow;
        travelBeats = Mathf.Max(1, beatSteps);
        hueColor = visualHueColor;
        startSaturation = Mathf.Clamp01(visualStartSaturation);
        endSaturation = Mathf.Clamp01(visualEndSaturation);
        approachLightShown = false;

        CacheRenderer();
        // distancePower가 1보다 크면 마지막 박자로 갈수록 이동량이 커집니다.
        BuildBeatStepPoints(startPosition, targetPosition, beatSteps, distancePower);
        UpdateColor(0f);
    }

    private void Update()
    {
        if (IsConsumed)
        {
            return;
        }

        double dspNow = AudioSettings.dspTime;
        // 현재 위치는 프레임 누적값이 아니라 현재 DSP 시각에서 직접 계산합니다.
        transform.position = EvaluateBeatStepPosition(dspNow);
        TryShowApproachLight(dspNow);
        UpdateColor(GetTravelProgress(dspNow));

        // 도착 뒤 판정 시간이 지나면 미스로 처리합니다.
        if (dspNow > arrivalDsp + missWindowSeconds)
        {
            IsConsumed = true;
            controller.RegisterMiss(this);
            Destroy(gameObject);
        }
    }

    private void CacheRenderer()
    {
        // 나중에 프리팹 구조가 바뀌어도 자식 렌더러를 찾을 수 있게 InChildren를 씁니다.
        if (enemyRenderer != null)
        {
            return;
        }

        enemyRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void BuildBeatStepPoints(Vector3 start, Vector3 end, int beatSteps, float distancePower)
    {
        // 박자 수만큼 이동 지점을 만들고, 곡선 보간으로 마지막 박자의 이동량을 더 크게 둡니다.
        int stepCount = Mathf.Max(1, beatSteps);
        float power = Mathf.Max(1f, distancePower);
        beatStepPoints = new Vector3[stepCount + 1];

        for (int i = 0; i <= stepCount; i++)
        {
            float normalizedStep = i / (float)stepCount;
            float distanceRatio = Mathf.Pow(normalizedStep, power);
            beatStepPoints[i] = Vector3.Lerp(start, end, distanceRatio);
        }
    }

    private void TryShowApproachLight(double dspNow)
    {
        // 2박자 적은 첫 번째 이동 도착점에서 빨간 빛을 켭니다.
        // 3박자 이상 적은 두 번째 이동 도착점에서 노란 빛을 켭니다.
        if (approachLightShown || travelBeats < 2)
        {
            return;
        }

        int lightStep = travelBeats == 2 ? 1 : 2;
        double lightStepDsp = spawnDsp + secondsPerBeat * lightStep;
        if (dspNow < lightStepDsp)
        {
            return;
        }

        approachLightShown = true;

        if (travelBeats == 2)
        {
            controller.ShowFastApproachLight(transform.position);
            return;
        }

        controller.ShowApproachLight(transform.position);
    }

    private float GetTravelProgress(double dspNow)
    {
        // 채도 변화에 쓰는 전체 이동 진행률입니다.
        double travelDuration = Mathf.Max(0.001f, (float)(arrivalDsp - spawnDsp));
        return Mathf.Clamp01((float)((dspNow - spawnDsp) / travelDuration));
    }

    private void UpdateColor(float travelProgress)
    {
        // 원래 색의 Hue와 Value는 유지하고 Saturation만 올려서 점점 진하게 보이게 합니다.
        CacheRenderer();
        if (enemyRenderer == null)
        {
            return;
        }

        Color.RGBToHSV(hueColor, out float hue, out _, out float value);
        float saturation = Mathf.Lerp(startSaturation, endSaturation, travelProgress);
        currentColor = Color.HSVToRGB(hue, saturation, value);

        // Standard와 URP Lit 계열을 같이 커버하기 위해 두 컬러 이름에 모두 넣습니다.
        enemyRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", currentColor);
        propertyBlock.SetColor("_BaseColor", currentColor);
        enemyRenderer.SetPropertyBlock(propertyBlock);
    }

    private Vector3 EvaluateBeatStepPosition(double dspNow)
    {
        // 현재 DSP 시각이 어느 박자 구간에 있는지 보고 해당 구간의 위치를 계산합니다.
        if (beatStepPoints == null || beatStepPoints.Length == 0)
        {
            return target;
        }

        if (dspNow <= spawnDsp)
        {
            return beatStepPoints[0];
        }

        Vector3 position = beatStepPoints[beatStepPoints.Length - 1];

        for (int step = 1; step < beatStepPoints.Length; step++)
        {
            // 각 박자의 끝점에 다음 지점으로 도착하고, 그 직전 짧은 시간 동안만 빠르게 이동합니다.
            double stepEndDsp = spawnDsp + step * secondsPerBeat;
            double stepStartDsp = stepEndDsp - secondsPerBeat * beatStepMovePortion;

            if (dspNow < stepStartDsp)
            {
                return beatStepPoints[step - 1];
            }

            if (dspNow <= stepEndDsp)
            {
                float ratio = Mathf.Clamp01((float)((dspNow - stepStartDsp) / (stepEndDsp - stepStartDsp)));
                return Vector3.Lerp(beatStepPoints[step - 1], beatStepPoints[step], ratio);
            }

            position = beatStepPoints[step];
        }

        return position;
    }

    public bool CanBeHit(double dspNow, float hitWindowSeconds)
    {
        // 도착 시각 전후의 허용 시간 안에 들어온 입력만 성공으로 봅니다.
        return !IsConsumed && Mathf.Abs((float)(dspNow - arrivalDsp)) <= hitWindowSeconds;
    }

    public void Consume()
    {
        // 한 번 히트되거나 미스 처리된 적은 중복 처리하지 않습니다.
        if (IsConsumed)
        {
            return;
        }

        IsConsumed = true;
        Destroy(gameObject);
    }
}
