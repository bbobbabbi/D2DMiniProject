using UnityEngine;

// 한 박자에 동시에 나올 수 있는 적 조합을 정의합니다.
public static class BeatSpawnPatternCatalog
{
    // 대각 적이 나올 때는 다른 적이 같이 나오지 않게 하고, 위+좌/우 조합도 금지합니다.
    private static readonly BeatDirection[][] AllowedPatterns =
    {
        new[] { BeatDirection.Left },
        new[] { BeatDirection.Right },
        new[] { BeatDirection.Up },
        new[] { BeatDirection.UpLeft },
        new[] { BeatDirection.UpRight },
        new[] { BeatDirection.Left, BeatDirection.Right },
    };

    public static BeatDirection[] GetRandomPattern()
    {
        // 허용된 패턴 중 하나를 랜덤으로 골라 컨트롤러에 넘깁니다.
        return AllowedPatterns[Random.Range(0, AllowedPatterns.Length)];
    }
}
