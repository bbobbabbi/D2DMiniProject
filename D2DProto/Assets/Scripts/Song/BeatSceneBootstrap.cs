using UnityEngine;
using UnityEngine.SceneManagement;

// 씬이 바뀔 때마다 현재 씬에 필요한 런타임 오브젝트를 자동으로 설치합니다.
public static class BeatSceneBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void HookSceneLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == BeatScenes.Start)
        {
            InstallSongSelect();
            return;
        }

        InstallGame();
    }

    private static void InstallSongSelect()
    {
        if (Object.FindObjectOfType<SongSelectController>() != null)
        {
            return;
        }

        GameObject go = new GameObject("Song Select");
        go.AddComponent<SongSelectController>();
    }

    private static void InstallGame()
    {
        if (Object.FindObjectOfType<BeatPrototypeController>() != null)
        {
            return;
        }

        GameObject go = new GameObject("Beat Game");
        go.AddComponent<BeatPrototypeController>();
    }
}
