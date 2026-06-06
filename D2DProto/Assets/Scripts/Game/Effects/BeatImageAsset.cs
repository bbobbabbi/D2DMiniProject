using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// 이미지 파일을 Sprite로 가져오는 공용 로더입니다.
// 나중에 D2D에서도 resourcePath와 editorAssetPath만 바꿔서 같은 방식으로 재사용할 수 있습니다.
public static class BeatImageAsset
{
    private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

    public static Sprite LoadSprite(string resourcePath, string editorAssetPath, float pixelsPerUnit = 100f)
    {
        string cacheKey = $"{resourcePath}|{editorAssetPath}|{pixelsPerUnit}";
        if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
        {
            return cached;
        }

        Sprite sprite = LoadFromResources(resourcePath, pixelsPerUnit);

#if UNITY_EDITOR
        if (sprite == null)
        {
            sprite = LoadFromEditorPath(editorAssetPath, pixelsPerUnit);
        }
#endif

        if (sprite != null)
        {
            SpriteCache[cacheKey] = sprite;
        }

        return sprite;
    }

    private static Sprite LoadFromResources(string resourcePath, float pixelsPerUnit)
    {
        if (string.IsNullOrEmpty(resourcePath))
        {
            return null;
        }

        // Assets/Resources 아래로 옮긴 이미지는 빌드에서도 이 경로로 바로 읽힙니다.
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null)
        {
            return sprite;
        }

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        return CreateSprite(texture, pixelsPerUnit);
    }

#if UNITY_EDITOR
    private static Sprite LoadFromEditorPath(string editorAssetPath, float pixelsPerUnit)
    {
        if (string.IsNullOrEmpty(editorAssetPath))
        {
            return null;
        }

        // 현재 프로젝트처럼 Assets/Resource 폴더에 둔 파일은 에디터에서 이 경로로 읽습니다.
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(editorAssetPath);
        if (sprite != null)
        {
            return sprite;
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(editorAssetPath);
        return CreateSprite(texture, pixelsPerUnit);
    }
#endif

    private static Sprite CreateSprite(Texture2D texture, float pixelsPerUnit)
    {
        if (texture == null)
        {
            return null;
        }

        float safePixelsPerUnit = Mathf.Max(1f, pixelsPerUnit);
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            safePixelsPerUnit);
        sprite.name = $"{texture.name} Sprite";
        return sprite;
    }
}
