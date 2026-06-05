using UnityEngine;
using UnityEngine.SceneManagement;

// Installs the correct runtime object whenever scenes change.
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
