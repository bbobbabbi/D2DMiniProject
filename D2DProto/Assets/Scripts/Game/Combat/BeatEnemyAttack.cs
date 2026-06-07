using UnityEngine;

// 방어로만 막을 수 있는 적 공격입니다.
// 첫 박자에는 빨간 경고 빛만 띄우고, 다음 한 박자 동안 플레이어에게 직선으로 날아옵니다.
public sealed class BeatEnemyAttack : MonoBehaviour
{
    private BeatPrototypeController controller;
    private Vector3 start;
    private Vector3 target;
    private double launchDsp;
    private double arrivalDsp;
    private float missWindowSeconds;
    private Renderer attackRenderer;
    private MaterialPropertyBlock propertyBlock;

    public BeatDirection Direction { get; private set; }
    public bool IsConsumed { get; private set; }
    public double ArrivalDsp => arrivalDsp;

    public void Initialize(
        BeatPrototypeController owner,
        BeatDirection direction,
        Vector3 startPosition,
        Vector3 targetPosition,
        double launchTimeDsp,
        double arrivalTimeDsp,
        float missWindow,
        Color color)
    {
        controller = owner;
        IsConsumed = false;
        Direction = direction;
        start = startPosition;
        target = targetPosition;
        launchDsp = launchTimeDsp;
        arrivalDsp = arrivalTimeDsp;
        missWindowSeconds = missWindow;

        attackRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        SetVisible(false);
        ApplyColor(color);
    }

    private void Update()
    {
        if (IsConsumed)
        {
            return;
        }

        double dspNow = AudioSettings.dspTime;

        if (dspNow < launchDsp)
        {
            transform.position = start;
            return;
        }

        SetVisible(true);
        float rawProgress = Mathf.Clamp01((float)((dspNow - launchDsp) / Mathf.Max(0.001f, (float)(arrivalDsp - launchDsp))));
        float progress = EaseInFast(rawProgress);
        transform.position = Vector3.Lerp(start, target, progress);

        if (dspNow > arrivalDsp + missWindowSeconds)
        {
            Consume();
            controller.RegisterAttackMiss(this);
        }
    }

    private void ApplyColor(Color color)
    {
        if (attackRenderer == null)
        {
            return;
        }

        attackRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", color);
        propertyBlock.SetColor("_BaseColor", color);
        attackRenderer.SetPropertyBlock(propertyBlock);
    }

    private void SetVisible(bool visible)
    {
        if (attackRenderer != null)
        {
            attackRenderer.enabled = visible;
        }
    }

    private static float EaseInFast(float t)
    {
        // 초반에는 천천히 움직이고, 플레이어에게 가까워질수록 급격히 빨라진다.
        t = Mathf.Clamp01(t);
        return Mathf.Pow(t, 4f);
    }

    public bool CanBeBlocked(double dspNow, float blockWindowSeconds)
    {
        return !IsConsumed && Mathf.Abs((float)(dspNow - arrivalDsp)) <= blockWindowSeconds;
    }

    public void Consume()
    {
        if (IsConsumed)
        {
            return;
        }

        IsConsumed = true;
        gameObject.SetActive(false);
    }
}
