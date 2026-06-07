using UnityEngine;

// 스페이스바를 누른 상태에서 방향키를 입력했을 때 켜지는 방어 판정입니다.
// 일반 적은 처리하지 않고 BeatEnemyAttack만 막습니다.
public sealed class BeatGuardHitbox : MonoBehaviour
{
    private BeatPrototypeController controller;
    private BeatDirection direction;
    private BoxCollider boxCollider;
    private float activeUntil;
    private float holdSeconds;

    public void Initialize(BeatPrototypeController owner, BeatDirection guardDirection, float guardHoldSeconds)
    {
        controller = owner;
        direction = guardDirection;
        holdSeconds = guardHoldSeconds;
        boxCollider = GetComponent<BoxCollider>();
    }

    public bool Fire()
    {
        activeUntil = Time.time + holdSeconds;
        gameObject.SetActive(true);
        return CheckOverlaps();
    }

    private void Update()
    {
        CheckOverlaps();

        if (Time.time >= activeUntil)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryBlock(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryBlock(other);
    }

    private bool CheckOverlaps()
    {
        if (boxCollider == null)
        {
            return false;
        }

        bool touchedAttack = false;
        Bounds bounds = boxCollider.bounds;
        Collider[] overlaps = Physics.OverlapBox(
            bounds.center,
            bounds.extents,
            transform.rotation,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < overlaps.Length; i++)
        {
            touchedAttack |= TryBlock(overlaps[i]);
        }

        return touchedAttack;
    }

    private bool TryBlock(Collider other)
    {
        BeatEnemyAttack attack = other.GetComponentInParent<BeatEnemyAttack>();
        if (attack == null || attack.Direction != direction)
        {
            return false;
        }

        return controller.TryBlockAttack(attack, direction);
    }
}
