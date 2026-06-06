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

        // Unity 버전이나 렌더 파이프라인에 따라 Standard가 없을 수 있어 Diffuse로 대체합니다.
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        // 런타임 생성 오브젝트 전용 머티리얼을 만들고 색을 설정합니다.
        Material material = new Material(shader);
        material.color = color;
        renderer.material = material;
    }
}
