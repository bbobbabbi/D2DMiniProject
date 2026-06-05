using UnityEngine;

// 하나의 적/히트 방향과 그 방향의 월드 벡터를 묶은 값 타입입니다.
public readonly struct BeatLane
{
    public readonly BeatDirection Direction;
    public readonly Vector3 DirectionVector;

    public BeatLane(BeatDirection direction, Vector3 directionVector)
    {
        // 대각선 방향도 같은 거리에서 스폰되도록 정규화합니다.
        Direction = direction;
        DirectionVector = directionVector.normalized;
    }
}

// 게임에서 사용할 모든 방향 레인을 한 곳에서 관리합니다.
public static class BeatLaneCatalog
{
    // 순서는 히트박스 생성과 랜덤 스폰 후보 구성에 사용됩니다.
    public static readonly BeatLane[] All =
    {
        new BeatLane(BeatDirection.Left, Vector3.left),
        new BeatLane(BeatDirection.Right, Vector3.right),
        new BeatLane(BeatDirection.Up, Vector3.up),
        new BeatLane(BeatDirection.UpLeft, new Vector3(-1f, 1f, 0f)),
        new BeatLane(BeatDirection.UpRight, new Vector3(1f, 1f, 0f)),
    };

    public static BeatLane Get(BeatDirection direction)
    {
        // enum에서 실제 방향 벡터를 찾습니다.
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Direction == direction)
            {
                return All[i];
            }
        }

        // 잘못된 값이 들어오면 안전하게 Left를 반환합니다.
        return All[0];
    }
}
