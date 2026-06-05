// Keeps the selected song alive while moving from StartScene to GameScene.
public static class SongChoice
{
    private static SongInfo selected;

    public static SongInfo Current => selected;

    public static void Select(SongInfo song)
    {
        selected = song;
    }

    public static SongInfo GetOrDefault()
    {
        if (selected != null)
        {
            return selected;
        }

        return SongLibrary.DefaultSong;
    }

    public static SongInfo GetForScene(string sceneName)
    {
        // SampleScene ignores previous selections and always plays zzz.
        if (sceneName == "SampleScene")
        {
            return SongLibrary.SampleSceneSong;
        }

        // GameScene uses the song selected on the start screen.
        if (selected != null)
        {
            return selected;
        }

        // Direct GameScene play falls back to the default song.
        return SongLibrary.DefaultSong;
    }
}
