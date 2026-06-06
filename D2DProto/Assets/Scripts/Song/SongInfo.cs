// 프로토타입에서 곡 하나를 실행하는 데 필요한 데이터입니다.
public sealed class SongInfo
{
    public readonly string Id;
    public readonly string Title;
    public readonly string ResourceName;
    public readonly string AssetPath;
    // BeatPrototypeController.BeatSec에서 사용합니다. SongInfo마다 BPM을 다르게 둘 수 있습니다.
    public readonly float Bpm;
    // 오디오 클립 안에서 0번 박자가 시작되는 위치를 조절합니다.
    public readonly float Offset;
    // 게임 시작 시 BeatPrototypeController로 복사되는 곡별 플레이 튜닝입니다.
    public readonly float SpawnEvery;
    public readonly int[] TravelBeats;
    public readonly float MovePart;
    public readonly float MovePower;
    // 연속 입력 패턴은 초가 아니라 박자 단위로 계산합니다.
    public readonly float ChainChance;
    public readonly int ChainMin;
    public readonly int ChainMax;
    public readonly int ChainStep;

    public SongInfo(
        string id,
        string title,
        string resourceName,
        string assetPath,
        float bpm,
        float offset,
        float spawnEvery,
        int[] travelBeats,
        float movePart,
        float movePower,
        float chainChance = 0.35f,
        int chainMin = 2,
        int chainMax = 3,
        int chainStep = 1)
    {
        Id = id;
        Title = title;
        ResourceName = resourceName;
        AssetPath = assetPath;
        Bpm = bpm;
        Offset = offset;
        SpawnEvery = spawnEvery;
        TravelBeats = travelBeats;
        MovePart = movePart;
        MovePower = movePower;
        ChainChance = chainChance;
        ChainMin = chainMin;
        ChainMax = chainMax;
        ChainStep = chainStep;
    }
}
