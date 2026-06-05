using UnityEngine;

// 히트 성공 시 플레이어가 살짝 커졌다 돌아오는 펀치 스케일 효과입니다.
public sealed class BeatPunchScale : MonoBehaviour
{
    // 원래 크기로 복구하기 위해 기준 스케일을 저장합니다.
    private Vector3 baseScale;
    private float duration;
    private float remaining;
    private float scaleMultiplier = 1f;

    private void Awake()
    {
        // 시작 스케일을 기준값으로 둡니다.
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        // 다시 켜질 때 현재 스케일을 기준으로 재설정합니다.
        baseScale = transform.localScale;
    }

    private void Update()
    {
        // 효과 시간이 끝나면 정확히 원래 스케일로 되돌립니다.
        if (remaining <= 0f)
        {
            transform.localScale = baseScale;
            return;
        }

        remaining -= Time.unscaledDeltaTime;
        // Sin 곡선으로 커졌다가 자연스럽게 줄어드는 한 번의 펀치를 만듭니다.
        float progress = duration <= 0f ? 1f : 1f - Mathf.Clamp01(remaining / duration);
        float punch = Mathf.Sin(progress * Mathf.PI);
        transform.localScale = baseScale * Mathf.Lerp(1f, scaleMultiplier, punch);
    }

    public void Punch(float punchDuration, float punchScale)
    {
        // 새 히트가 들어오면 펀치 효과를 처음부터 다시 재생합니다.
        duration = Mathf.Max(0.001f, punchDuration);
        remaining = duration;
        scaleMultiplier = Mathf.Max(1f, punchScale);
    }
}
