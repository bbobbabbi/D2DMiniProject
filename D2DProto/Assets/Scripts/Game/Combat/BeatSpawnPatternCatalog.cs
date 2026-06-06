using UnityEngine;

// 한 박자에 동시에 나올 수 있는 적 조합을 정의합니다.
public static class BeatSpawnPatternCatalog
{
    private static readonly BeatDirection[][] SinglePatterns =
    {
        new[] { BeatDirection.Left },
        new[] { BeatDirection.Right },
        new[] { BeatDirection.Up },
        new[] { BeatDirection.UpLeft },
        new[] { BeatDirection.UpRight },
    };

    // 서로 입력이 꼬이는 조합은 피하고, 동시에 처리 가능한 조합만 둡니다.
    private static readonly BeatDirection[][] MultiPatterns =
    {
        new[] { BeatDirection.Left },
        new[] { BeatDirection.Right },
        new[] { BeatDirection.Up },
        new[] { BeatDirection.UpLeft },
        new[] { BeatDirection.UpRight },
        new[] { BeatDirection.Left, BeatDirection.Right },
    };

    public static BeatDirection[] GetRandomPattern(bool allowMultiPattern)
    {
        BeatDirection[][] source = allowMultiPattern ? MultiPatterns : SinglePatterns;
        return source[Random.Range(0, source.Length)];
    }
}
