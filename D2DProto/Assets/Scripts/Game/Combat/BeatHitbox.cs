using UnityEngine;

// 플레이어 주변에 잠깐 켜지는 공격 판정입니다.
public sealed class BeatHitbox : MonoBehaviour
{
    // 실제 히트 성공 여부는 컨트롤러가 타이밍까지 포함해서 판단합니다.
    private BeatPrototypeController controller;
    private BeatDirection direction;
    private BoxCollider boxCollider;
    // Time.time 기준으로 히트박스를 언제 끌지 저장합니다.
    private float activeUntil;
    private float holdSeconds;

    public void Initialize(BeatPrototypeController owner, BeatDirection hitDirection, float attackHoldSeconds)
    {
        // 방향별 히트박스가 자기 방향의 적만 처리하도록 방향을 기억합니다.
        controller = owner;
        direction = hitDirection;
        holdSeconds = attackHoldSeconds;
        boxCollider = GetComponent<BoxCollider>();
    }

    public bool Fire()
    {
        // 공격 키를 누르면 짧은 시간 동안 오브젝트를 켜고 즉시 겹침 검사를 합니다.
        activeUntil = Time.time + holdSeconds;
        gameObject.SetActive(true);
        return CheckOverlaps();
    }

    private void Update()
    {
        // 같은 프레임에 Trigger 이벤트가 빠지는 경우를 보완하기 위해 직접 OverlapBox도 검사합니다.
        CheckOverlaps();

        if (Time.time >= activeUntil)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 물리 Trigger로 들어오는 적을 처리합니다.
        TryHit(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // 이미 겹친 상태에서 히트박스가 켜지는 경우도 처리합니다.
        TryHit(other);
    }

    private bool CheckOverlaps()
    {
        // 활성화 직후 같은 프레임의 겹침 누락을 줄이기 위한 수동 충돌 검사입니다.
        if (boxCollider == null)
        {
            return false;
        }

        bool touchedEnemy = false;
        Bounds bounds = boxCollider.bounds;
        Collider[] overlaps = Physics.OverlapBox(
            bounds.center,
            bounds.extents,
            transform.rotation,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < overlaps.Length; i++)
        {
            touchedEnemy |= TryHit(overlaps[i]);
        }

        return touchedEnemy;
    }

    private bool TryHit(Collider other)
    {
        // 적이 아니거나 방향이 다르면 이 히트박스에서는 처리하지 않습니다.
        BeatEnemy enemy = other.GetComponentInParent<BeatEnemy>();
        if (enemy == null || enemy.Direction != direction)
        {
            return false;
        }

        // 이 입력이 적과 실제로 닿았다는 사실은 돌려주고, 성공 판정은 컨트롤러에 맡깁니다.
        controller.TryHitEnemy(enemy, direction);
        return true;
    }
}
