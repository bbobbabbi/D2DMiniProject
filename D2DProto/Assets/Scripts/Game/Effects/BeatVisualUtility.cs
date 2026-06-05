using UnityEngine;

// 프로토타입 오브젝트에 간단한 머티리얼 색을 입히는 공용 유틸입니다.
public static class BeatVisualUtility
{
    public static void SetMaterial(GameObject target, Color color)
    {
        // 렌더러가 없는 오브젝트에는 색을 입힐 수 없으므로 바로 빠져나옵니다.
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        // Unity 버전/렌더 파이프라인에 따라 Standard가 없을 수 있어 Diffuse도 fallback으로 둡니다.
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        // 런타임 임시 오브젝트용 머티리얼을 만들고 색을 넣습니다.
        Material material = new Material(shader);
        material.color = color;
        renderer.material = material;
    }
}
