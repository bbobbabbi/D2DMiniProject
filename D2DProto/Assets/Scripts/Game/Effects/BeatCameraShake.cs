using UnityEngine;

// 히트 성공 시 카메라를 짧게 흔들어 타격감을 만듭니다.
public sealed class BeatCameraShake : MonoBehaviour
{
    // 흔들림이 끝나면 돌아갈 기준 위치입니다.
    private Vector3 baseLocalPosition;
    private float duration;
    private float remaining;
    private float amplitude;

    private void Awake()
    {
        // 시작 시 카메라의 원래 localPosition을 기억합니다.
        baseLocalPosition = transform.localPosition;
    }

    private void OnEnable()
    {
        // 컴포넌트가 다시 켜질 때 현재 위치를 기준으로 재설정합니다.
        baseLocalPosition = transform.localPosition;
    }

    private void LateUpdate()
    {
        // 흔들림이 끝났으면 정확히 원래 위치로 복귀합니다.
        if (remaining <= 0f)
        {
            transform.localPosition = baseLocalPosition;
            amplitude = 0f;
            return;
        }

        remaining -= Time.unscaledDeltaTime;
        // 시간이 지날수록 흔들림을 줄여 딱 치고 빠지는 느낌을 줍니다.
        float fade = duration <= 0f ? 0f : Mathf.Clamp01(remaining / duration);
        Vector2 shake = Random.insideUnitCircle * amplitude * fade;
        transform.localPosition = baseLocalPosition + new Vector3(shake.x, shake.y, 0f);
    }

    public void Shake(float shakeDuration, float shakeAmplitude)
    {
        // 연속 히트가 들어오면 남은 흔들림과 새 흔들림 중 더 강한 값을 사용합니다.
        duration = Mathf.Max(0.001f, shakeDuration);
        if (remaining <= 0f)
        {
            amplitude = shakeAmplitude;
        }
        else
        {
            amplitude = Mathf.Max(amplitude, shakeAmplitude);
        }

        remaining = Mathf.Max(remaining, duration);
    }
}
