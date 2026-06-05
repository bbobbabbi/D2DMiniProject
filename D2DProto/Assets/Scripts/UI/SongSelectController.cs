using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-created start screen. It lists songs and loads the game scene with the selected song.
public sealed class SongSelectController : MonoBehaviour
{
    private readonly List<GameObject> buttons = new List<GameObject>();
    private Font font;

    private void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        }

        EnsureEventSystem();
        BuildUi();
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("Song Select Canvas", typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject bgObject = new GameObject("Background", typeof(RectTransform));
        bgObject.transform.SetParent(canvasObject.transform, false);
        RectTransform bgRect = bgObject.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image bg = bgObject.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.05f, 0.07f, 1f);

        CreateText(canvasObject.transform, "Rhythm Prototype", new Vector2(0f, 210f), 44, TextAnchor.MiddleCenter);
        CreateText(canvasObject.transform, "Select Song", new Vector2(0f, 150f), 24, TextAnchor.MiddleCenter);

        List<SongInfo> songs = SongLibrary.GetSongs();
        for (int i = 0; i < songs.Count; i++)
        {
            CreateSongButton(canvasObject.transform, songs[i], new Vector2(0f, 70f - i * 70f));
        }
    }

    private void CreateSongButton(Transform parent, SongInfo song, Vector2 anchoredPos)
    {
        GameObject obj = new GameObject($"{song.Title} Button", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(360f, 52f);
        rt.anchoredPosition = anchoredPos;

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.16f, 0.18f, 0.22f, 1f);

        Button button = obj.AddComponent<Button>();
        SongInfo captured = song;
        button.onClick.AddListener(() => SelectSong(captured));

        CreateText(obj.transform, $"{song.Title}   BPM {song.Bpm:0}", Vector2.zero, 20, TextAnchor.MiddleCenter);
        buttons.Add(obj);
    }

    private Text CreateText(Transform parent, string value, Vector2 anchoredPos, int size, TextAnchor anchor)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(620f, 54f);
        rt.anchoredPosition = anchoredPos;

        Text text = obj.AddComponent<Text>();
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        return text;
    }

    private void SelectSong(SongInfo song)
    {
        // The selected SongInfo carries BPM and movement tuning into GameScene.
        SongChoice.Select(song);
        SceneManager.LoadScene(BeatScenes.Game);
    }
}
