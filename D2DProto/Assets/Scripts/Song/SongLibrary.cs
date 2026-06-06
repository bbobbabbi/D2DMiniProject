using System.Collections.Generic;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

// 시작 화면에 보여줄 곡 목록입니다. 에디터 실행 중에는 Assets/Resource의 새 mp3도 자동으로 추가합니다.
public static class SongLibrary
{
    // 곡별 BPM과 플레이 튜닝은 여기서 정의합니다.
    // 마지막 네 값은 연속 스폰 확률, 최소 개수, 최대 개수, 박자 간격입니다.
    private static readonly SongInfo[] BuiltIns =
    {
        new SongInfo("kanden", "Kanden", "Kanden", "Assets/Resource/Kanden.mp3", 103f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f, 0.4f, 2, 3, 1),
        new SongInfo("zzz", "zzz", "zzz", "Assets/Resource/zzz.mp3", 120f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f, 0.4f, 2, 3, 1),
    };

    // 곡을 고르지 않고 GameScene을 바로 실행할 때 쓰는 기본 곡입니다.
    public static SongInfo DefaultSong => BuiltIns[0];
    // SampleScene을 바로 실행할 때는 zzz를 테스트 곡으로 씁니다.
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

            // 목록에 직접 등록되지 않은 곡도 안전 기본값으로 바로 플레이할 수 있게 합니다.
            // 정확한 BPM과 패턴을 맞추려면 위 BuiltIns에 SongInfo를 추가하면 됩니다.
            songs.Add(new SongInfo(name.ToLowerInvariant(), name, name, path, 156f, 0f, 2f, new[] { 2, 3 }, 0.22f, 1.65f, 0.4f, 2, 3, 1));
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
