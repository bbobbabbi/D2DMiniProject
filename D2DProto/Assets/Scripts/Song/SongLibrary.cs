using System.Collections.Generic;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

// Song list for the start screen. New mp3 clips under Assets/Resource appear automatically in editor play mode.
public static class SongLibrary
{
    // Per-song BPM is defined here.
    // zzz currently uses 120 BPM as a placeholder until its real BPM is tuned.
    private static readonly SongInfo[] BuiltIns =
    {
        new SongInfo("kanden", "Kanden", "Kanden", "Assets/Resource/Kanden.mp3", 103f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f),
        new SongInfo("zzz", "zzz", "zzz", "Assets/Resource/zzz.mp3", 120f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f),
    };

    // Direct GameScene play uses this when no song was selected.
    public static SongInfo DefaultSong => BuiltIns[0];
    // Direct SampleScene play should test zzz.
    public static SongInfo SampleSceneSong => BuiltIns[1];

    public static List<SongInfo> GetSongs()
    {
        List<SongInfo> songs = new List<SongInfo>(BuiltIns);

#if UNITY_EDITOR
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resource" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            string name = Path.GetFileNameWithoutExtension(path);

            if (string.Equals(name, "kick", System.StringComparison.OrdinalIgnoreCase) || ContainsPath(songs, path))
            {
                continue;
            }

            // Unknown songs are playable immediately with safe defaults.
            // They start at 120 BPM until a real SongInfo entry is added above.
            songs.Add(new SongInfo(name.ToLowerInvariant(), name, name, path, 156f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f));
        }
#endif

        return songs;
    }

    private static bool ContainsPath(List<SongInfo> songs, string path)
    {
        for (int i = 0; i < songs.Count; i++)
        {
            if (songs[i].AssetPath == path)
            {
                return true;
            }
        }

        return false;
    }
}
