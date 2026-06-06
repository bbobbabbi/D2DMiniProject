// StartScene에서 고른 곡과 레벨 정보를 GameScene으로 넘어갈 때까지 보관합니다.
public static class SongChoice
{
    private static SongInfo selectedSong;
    private static LevelInfo selectedLevel;

    public static SongInfo Current => selectedSong;
    public static LevelInfo CurrentLevel => selectedLevel ?? LevelLibrary.DefaultLevel;

    public static void Select(SongInfo song, LevelInfo level)
    {
        selectedSong = song;
        selectedLevel = level ?? LevelLibrary.DefaultLevel;
    }

    public static SongInfo GetOrDefault()
    {
        if (selectedSong != null)
        {
            return selectedSong;
        }

        return SongLibrary.DefaultSong;
    }

    public static SongInfo GetForScene(string sceneName)
    {
        // SampleScene은 이전 선택을 무시하고 항상 zzz 테스트 곡을 재생합니다.
        if (sceneName == "SampleScene")
        {
            return SongLibrary.SampleSceneSong;
        }

        // GameScene은 시작 화면에서 선택한 곡을 사용합니다.
        if (selectedSong != null)
        {
            return selectedSong;
        }

        // GameScene을 바로 실행하면 기본 곡으로 시작합니다.
        return SongLibrary.DefaultSong;
    }

    public static LevelInfo GetLevelForScene(string sceneName)
    {
        // SampleScene은 연속/엇박 패턴을 바로 테스트할 수 있게 Chain 레벨을 씁니다.
        if (sceneName == "SampleScene")
        {
            return LevelLibrary.SampleSceneLevel;
        }

        if (selectedLevel != null)
        {
            return selectedLevel;
        }

        return LevelLibrary.DefaultLevel;
    }
}
