// 시작 화면에서 고를 수 있는 레벨 목록입니다.
public static class LevelLibrary
{
    public static readonly LevelInfo Single = new LevelInfo("single", "Single", 0f, 0f, 0.5f, false);
    public static readonly LevelInfo Chain = new LevelInfo("chain", "Chain", 1f, 0f, 0.5f, true);
    public static readonly LevelInfo Offbeat = new LevelInfo("offbeat", "Offbeat", 1f, 0.45f, 0.5f, true);

    public static readonly LevelInfo[] All =
    {
        Single,
        Chain,
        Offbeat,
    };

    public static LevelInfo DefaultLevel => Single;
    public static LevelInfo SampleSceneLevel => Offbeat;
}
