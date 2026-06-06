// 곡과 별개로 선택하는 플레이 난이도/패턴 정보입니다.
public sealed class LevelInfo
{
    public readonly string Id;
    public readonly string Title;
    public readonly float ChainScale;
    public readonly float OffbeatChance;
    public readonly float OffbeatStep;
    public readonly bool AllowMultiPatterns;

    public LevelInfo(string id, string title, float chainScale, float offbeatChance, float offbeatStep, bool allowMultiPatterns)
    {
        Id = id;
        Title = title;
        ChainScale = chainScale;
        OffbeatChance = offbeatChance;
        OffbeatStep = offbeatStep;
        AllowMultiPatterns = allowMultiPatterns;
    }
}
