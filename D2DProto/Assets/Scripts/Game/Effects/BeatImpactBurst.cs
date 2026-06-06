using UnityEngine;

// 적을 맞췄을 때 짧게 터지는 큐브 파편 이펙트입니다.
public sealed class BeatImpactBurst : MonoBehaviour
{
    // 각 파편은 독립적인 속도와 수명을 가집니다.
    private Vector3 velocity;
    private float lifetime;
    private float age;
    // MaterialPropertyBlock으로 색만 바꿔 불필요한 머티리얼 생성을 줄입니다.
    private Renderer shardRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color color;

    public static void Spawn(Vector3 position, Color color, float strength)
    {
        // 콤보가 높거나 2박자 적이면 strength가 올라가 파편 수가 조금 늘어납니다.
        int shardCount = Mathf.RoundToInt(Mathf.Lerp(7f, 11f, Mathf.Clamp01(strength - 1f)));

        for (int i = 0; i < shardCount; i++)
        {
            // 프로토타입용으로 간단한 큐브 파편을 런타임에 생성합니다.
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Beat Hit Shard";
            shard.transform.position = position + new Vector3(0f, 0f, -0.05f);
            shard.transform.localScale = Vector3.one * Random.Range(0.07f, 0.13f) * strength;

            Collider collider = shard.GetComponent<Collider>();
            if (collider != null)
            {
                // 파편은 시각 효과라 충돌 판정에 참여하지 않습니다.
                Destroy(collider);
            }

            BeatVisualUtility.SetMaterial(shard, Color.white);

            BeatImpactBurst burst = shard.AddComponent<BeatImpactBurst>();
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.01f)
            {
                // 아주 드물게 zero vector가 나오면 위쪽으로 튀게 합니다.
                direction = Vector2.up;
            }

            float speed = Random.Range(2.2f, 4.1f) * strength;
            burst.Initialize(new Vector3(direction.x, direction.y, 0f) * speed, Random.Range(0.16f, 0.25f), color);
        }
    }

    private void Initialize(Vector3 startVelocity, float shardLifetime, Color shardColor)
    {
        // 적 색을 이어받되, 너무 어둡지 않게 흰색을 조금 섞습니다.
        velocity = startVelocity;
        lifetime = Mathf.Max(0.01f, shardLifetime);
        color = Color.Lerp(Color.white, shardColor, 0.85f);
        shardRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        ApplyColor(1f);
    }

    private void Update()
    {
        // 타임스케일 변화와 상관없이 일정하게 사라지도록 unscaledDeltaTime을 씁니다.
        age += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(age / lifetime);

        // 밖으로 튀면서 점점 작아지고 감속합니다.
        transform.position += velocity * Time.unscaledDeltaTime;
        transform.localScale *= Mathf.Exp(-6f * Time.unscaledDeltaTime);
        velocity = Vector3.Lerp(velocity, Vector3.zero, 9f * Time.unscaledDeltaTime);
        ApplyColor(1f - progress);

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyColor(float alpha)
    {
        // 남은 수명에 따라 알파를 낮춰 자연스럽게 사라지게 합니다.
        if (shardRenderer == null)
        {
            return;
        }

        Color faded = new Color(color.r, color.g, color.b, alpha);
        shardRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", faded);
        propertyBlock.SetColor("_BaseColor", faded);
        shardRenderer.SetPropertyBlock(propertyBlock);
    }
}
