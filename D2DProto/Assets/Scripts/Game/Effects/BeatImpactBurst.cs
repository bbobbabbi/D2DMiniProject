using UnityEngine;

// 적을 잡았을 때 짧게 퍼지는 큐브 파편 이펙트입니다.
public sealed class BeatImpactBurst : MonoBehaviour
{
    // 각 파편은 독립적인 속도와 수명을 가집니다.
    private Vector3 velocity;
    private float lifetime;
    private float age;
    // 파편 색을 MaterialPropertyBlock으로 바꿔 불필요한 머티리얼 생성을 줄입니다.
    private Renderer shardRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color color;

    public static void Spawn(Vector3 position, Color color, float strength)
    {
        // 강한 히트일수록 파편 수와 퍼지는 속도를 조금 늘립니다.
        int shardCount = Mathf.RoundToInt(Mathf.Lerp(7f, 11f, Mathf.Clamp01(strength - 1f)));

        for (int i = 0; i < shardCount; i++)
        {
            // 프로토타입용으로 간단한 큐브 파편을 런타임 생성합니다.
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Beat Hit Shard";
            shard.transform.position = position + new Vector3(0f, 0f, -0.05f);
            shard.transform.localScale = Vector3.one * Random.Range(0.07f, 0.13f) * strength;

            Collider collider = shard.GetComponent<Collider>();
            if (collider != null)
            {
                // 파편은 시각 효과일 뿐이므로 충돌에 참여하지 않습니다.
                Destroy(collider);
            }

            BeatVisualUtility.SetMaterial(shard, Color.white);

            BeatImpactBurst burst = shard.AddComponent<BeatImpactBurst>();
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.01f)
            {
                // 드물게 zero vector가 나오면 위쪽으로 튀게 합니다.
                direction = Vector2.up;
            }

            float speed = Random.Range(2.2f, 4.1f) * strength;
            burst.Initialize(new Vector3(direction.x, direction.y, 0f) * speed, Random.Range(0.16f, 0.25f), color);
        }
    }

    private void Initialize(Vector3 startVelocity, float shardLifetime, Color shardColor)
    {
        // 적 색을 이어받되, 순간적으로 번쩍이는 느낌을 위해 흰색을 조금 섞습니다.
        velocity = startVelocity;
        lifetime = Mathf.Max(0.01f, shardLifetime);
        color = Color.Lerp(Color.white, shardColor, 0.85f);
        shardRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        ApplyColor(1f);
    }

    private void Update()
    {
        // 파편은 unscaledDeltaTime을 써서 타임스케일 변화와 무관하게 사라집니다.
        age += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(age / lifetime);

        // 밖으로 튀며 점점 작아지고 감속합니다.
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
        // 수명 진행도에 따라 알파를 낮춰 사라지는 느낌을 줍니다.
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
