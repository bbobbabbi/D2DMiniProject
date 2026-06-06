using UnityEngine;

// 받은 Sprite를 카메라 화면의 위아래 끝에 닿도록 세로로 맞춰 잠깐 보여주는 공용 이펙트입니다.
public sealed class BeatScreenLight : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color baseColor;
    private float life;
    private float age;

    public static void FlashVertical(
        Sprite sprite,
        Vector3 anchorWorldPosition,
        float duration,
        float alpha,
        float widthScale,
        string objectName = "Beat Screen Light")
    {
        if (sprite == null)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        GameObject obj = new GameObject(objectName);
        BeatScreenLight lightFx = obj.AddComponent<BeatScreenLight>();
        lightFx.Initialize(sprite, camera, anchorWorldPosition, duration, alpha, widthScale);
    }

    private void Initialize(Sprite sprite, Camera camera, Vector3 anchorWorldPosition, float duration, float alpha, float widthScale)
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = 100;

        baseColor = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        spriteRenderer.color = baseColor;

        life = Mathf.Max(0.01f, duration);
        age = 0f;

        FitToCameraHeight(camera, anchorWorldPosition, Mathf.Max(0.01f, widthScale));
    }

    private void FitToCameraHeight(Camera camera, Vector3 anchorWorldPosition, float widthScale)
    {
        // 빛 이미지의 중심을 적 위치에 정확히 맞춥니다.
        // 중심이 화면 중앙이 아니어도 위아래 끝을 덮도록 필요한 높이를 다시 계산합니다.
        float screenHeight = GetHeightCoveringCameraFromAnchor(camera, anchorWorldPosition);
        transform.position = new Vector3(
            anchorWorldPosition.x,
            anchorWorldPosition.y,
            anchorWorldPosition.z - 0.1f);
        transform.rotation = Quaternion.identity;

        float spriteHeight = Mathf.Max(0.001f, spriteRenderer.sprite.bounds.size.y);
        float scale = screenHeight / spriteHeight;
        transform.localScale = new Vector3(scale * widthScale, scale, 1f);
    }

    private static float GetHeightCoveringCameraFromAnchor(Camera camera, Vector3 anchorWorldPosition)
    {
        if (camera.orthographic)
        {
            float topY = camera.transform.position.y + camera.orthographicSize;
            float bottomY = camera.transform.position.y - camera.orthographicSize;
            float toTopp = Mathf.Abs(topY - anchorWorldPosition.y);
            float toBottomm = Mathf.Abs(anchorWorldPosition.y - bottomY);
            return Mathf.Max(toTopp, toBottomm) * 2f;
        }

        // 원근 카메라에서도 같은 유틸을 쓸 수 있도록, 적 위치 기준으로 필요한 화면 높이를 계산합니다.
        float depth = Mathf.Abs(Vector3.Dot(anchorWorldPosition - camera.transform.position, camera.transform.forward));
        depth = Mathf.Max(0.1f, depth);
        Vector3 viewport = camera.WorldToViewportPoint(anchorWorldPosition);
        Vector3 top = camera.ViewportToWorldPoint(new Vector3(viewport.x, 1f, depth));
        Vector3 bottom = camera.ViewportToWorldPoint(new Vector3(viewport.x, 0f, depth));
        float toTop = Vector3.Distance(anchorWorldPosition, top);
        float toBottom = Vector3.Distance(anchorWorldPosition, bottom);
        return Mathf.Max(toTop, toBottom) * 2f;
    }

    private void Update()
    {
        age += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(age / life);

        // 처음엔 선명하게 켜지고 짧게 사라지도록 부드러운 감쇠를 줍니다.
        float alpha = baseColor.a * (1f - Mathf.SmoothStep(0f, 1f, progress));
        spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
