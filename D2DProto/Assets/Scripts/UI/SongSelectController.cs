using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 런타임에 만드는 시작 화면입니다. 곡과 레벨을 고른 뒤 게임 씬을 엽니다.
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

        CreateText(canvasObject.transform, "Rhythm Prototype", new Vector2(0f, 220f), 44, TextAnchor.MiddleCenter);
        CreateText(canvasObject.transform, "Select Song / Level", new Vector2(0f, 160f), 24, TextAnchor.MiddleCenter);

        List<SongInfo> songs = SongLibrary.GetSongs();
        for (int i = 0; i < songs.Count; i++)
        {
            CreateSongRow(canvasObject.transform, songs[i], 70f - i * 82f);
        }
    }

    private void CreateSongRow(Transform parent, SongInfo song, float y)
    {
        CreateText(parent, $"{song.Title}   BPM {song.Bpm:0}", new Vector2(-420f, y), 20, TextAnchor.MiddleLeft, new Vector2(280f, 46f));
        CreateSongButton(parent, song, LevelLibrary.Single, new Vector2(-90f, y), new Vector2(200f, 48f));
        CreateSongButton(parent, song, LevelLibrary.Chain, new Vector2(125f, y), new Vector2(200f, 48f));
        CreateSongButton(parent, song, LevelLibrary.Offbeat, new Vector2(340f, y), new Vector2(200f, 48f));
    }

    private void CreateSongButton(Transform parent, SongInfo song, LevelInfo level, Vector2 anchoredPos, Vector2 size)
    {
        GameObject obj = new GameObject($"{song.Title} {level.Title} Button", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;

        Image image = obj.AddComponent<Image>();
        image.color = level == LevelLibrary.Single
            ? new Color(0.16f, 0.18f, 0.22f, 1f)
            : level == LevelLibrary.Chain
            ? new Color(0.17f, 0.21f, 0.18f, 1f)
            : new Color(0.22f, 0.16f, 0.18f, 1f);

        Button button = obj.AddComponent<Button>();
        SongInfo capturedSong = song;
        LevelInfo capturedLevel = level;
        button.onClick.AddListener(() => SelectSong(capturedSong, capturedLevel));

        CreateText(obj.transform, level.Title, Vector2.zero, 19, TextAnchor.MiddleCenter, size);
        buttons.Add(obj);
    }

    private Text CreateText(Transform parent, string value, Vector2 anchoredPos, int size, TextAnchor anchor)
    {
        return CreateText(parent, value, anchoredPos, size, anchor, new Vector2(620f, 54f));
    }

    private Text CreateText(Transform parent, string value, Vector2 anchoredPos, int size, TextAnchor anchor, Vector2 rectSize)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = rectSize;
        rt.anchoredPosition = anchoredPos;

        Text text = obj.AddComponent<Text>();
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        return text;
    }

    private void SelectSong(SongInfo song, LevelInfo level)
    {
        // 선택한 SongInfo와 LevelInfo를 함께 넘겨 곡별 BPM과 레벨별 패턴을 동시에 적용합니다.
        SongChoice.Select(song, level);
        SceneManager.LoadScene(BeatScenes.Game);
    }
}
