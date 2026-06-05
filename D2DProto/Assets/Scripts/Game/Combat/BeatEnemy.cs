using UnityEngine;

// 한 명의 적이 박자에 맞춰 이동하고, 가까워질수록 색이 진해지도록 관리합니다.
public sealed class BeatEnemy : MonoBehaviour
{
    // 컨트롤러는 미스/히트 결과를 되돌려 받을 대상입니다.
    private BeatPrototypeController controller;
    // 적이 최종적으로 도착해야 하는 플레이어 위치입니다.
    private Vector3 target;
    // 박자별 이동 지점입니다. 예: 시작점, 1박 지점, 2박 지점, 도착점.
    private Vector3[] beatStepPoints;
    // 스폰과 도착 시각은 프레임 시간이 아니라 오디오 DSP 시간으로 저장합니다.
    private double spawnDsp;
    private double arrivalDsp;
    private float secondsPerBeat;
    // 각 박자의 마지막 몇 % 구간에서 다음 지점으로 움직일지 정합니다.
    private float beatStepMovePortion;
    private float missWindowSeconds;
    private int travelBeats;
    // 이동 진행도에 따라 이 색의 채도를 올립니다.
    private Color hueColor;
    private float startSaturation;
    private float endSaturation;
    private Color currentColor = Color.white;
    // 색 변경 시 material 인스턴스를 계속 만들지 않기 위한 렌더러 캐시입니다.
    private Renderer enemyRenderer;
    private MaterialPropertyBlock propertyBlock;

    // 히트박스가 적 방향과 일치하는지 확인할 때 사용합니다.
    public BeatDirection Direction { get; private set; }
    public bool IsConsumed { get; private set; }
    // 타이밍 판정 기준이 되는 도착 DSP 시각입니다.
    public double ArrivalDsp => arrivalDsp;
    // 2박자 적이면 히트 피드백을 더 강하게 주기 위해 노출합니다.
    public int TravelBeats => travelBeats;
    // 파편 이펙트가 현재 적 색을 이어받도록 노출합니다.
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
        // 스폰될 때 컨트롤러가 계산한 이동/시각/시각 효과 값을 받습니다.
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

        CacheRenderer();
        // distancePower가 1보다 크면 초반 이동은 적고 마지막 박자 이동은 큽니다.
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
        // 실제 위치와 색은 매 프레임 현재 DSP 시각에서 역산합니다.
        transform.position = EvaluateBeatStepPosition(dspNow);
        UpdateColor(GetTravelProgress(dspNow));

        // 도착 후 판정 시간을 넘기면 미스로 처리합니다.
        if (dspNow > arrivalDsp + missWindowSeconds)
        {
            IsConsumed = true;
            controller.RegisterMiss(this);
            Destroy(gameObject);
        }
    }

    private void CacheRenderer()
    {
        // 프리팹 구조가 바뀌어도 자식 렌더러를 찾을 수 있게 GetComponentInChildren을 씁니다.
        if (enemyRenderer != null)
        {
            return;
        }

        enemyRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void BuildBeatStepPoints(Vector3 start, Vector3 end, int beatSteps, float distancePower)
    {
        // 박자 수만큼 이동 지점을 만들고, Pow 곡선으로 마지막 박자 이동량을 더 크게 만듭니다.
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

    private float GetTravelProgress(double dspNow)
    {
        // 색 채도 변화에 쓰는 전체 이동 진행도입니다.
        double travelDuration = Mathf.Max(0.001f, (float)(arrivalDsp - spawnDsp));
        return Mathf.Clamp01((float)((dspNow - spawnDsp) / travelDuration));
    }

    private void UpdateColor(float travelProgress)
    {
        // 원래 색의 Hue/Value는 유지하고 Saturation만 올려서 점점 진하게 만듭니다.
        CacheRenderer();
        if (enemyRenderer == null)
        {
            return;
        }

        Color.RGBToHSV(hueColor, out float hue, out _, out float value);
        float saturation = Mathf.Lerp(startSaturation, endSaturation, travelProgress);
        currentColor = Color.HSVToRGB(hue, saturation, value);

        // Standard와 URP Lit 계열을 둘 다 커버하기 위해 두 컬러 이름을 같이 넣습니다.
        enemyRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", currentColor);
        propertyBlock.SetColor("_BaseColor", currentColor);
        enemyRenderer.SetPropertyBlock(propertyBlock);
    }

    private Vector3 EvaluateBeatStepPosition(double dspNow)
    {
        // 현재 DSP 시간이 어느 박자 구간에 있는지 보고 해당 구간의 위치를 계산합니다.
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
            // 각 박자의 끝점에 다음 지점에 도착하고, 그 직전 짧은 시간 동안만 빠르게 이동합니다.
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
        // 도착 시각 전후 hitWindowSeconds 안에 들어온 입력만 성공으로 봅니다.
        return !IsConsumed && Mathf.Abs((float)(dspNow - arrivalDsp)) <= hitWindowSeconds;
    }

    public void Consume()
    {
        // 한 번 히트/미스 처리된 적은 중복 처리하지 않습니다.
        if (IsConsumed)
        {
            return;
        }

        IsConsumed = true;
        Destroy(gameObject);
    }
}
