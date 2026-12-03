using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

internal static class TardeEnLaMina473
{
    const string SkyPath = "Assets/Cinematica473/Materiales/Cielo_de_tarde.mat";
    [InitializeOnLoadMethod]
    static void AlImportar() { EditorApplication.delayCall += Aplicar; }

    static Color ColorHex(string value)
    {
        ColorUtility.TryParseHtmlString("#"+value, out var color);
        return color;
    }

    static void Aplicar()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SampleScene.unity") return;
        var roots = scene.GetRootGameObjects();
        if (roots.Any(o=>o.name=="Sol de tarde")) return;
        var previous = roots.FirstOrDefault(o=>o.name=="Directional Light");
        var movie = roots.FirstOrDefault(o=>o.name=="Cinemática 473");
        if (!previous || !movie) return;
        var sun = previous.GetComponent<Light>();
        var marker = movie.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="montaña");
        var rig = movie.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="rig");
        if (!marker || !rig || !sun) return;
        var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
        if(!sky) {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky,SkyPath);
        }
        sky.SetFloat("_Exposure",0.55f);
        sky.SetFloat("_AtmosphereThickness",1.13f);
        sky.SetColor("_SkyTint",ColorHex("938EA3"));
        sky.SetColor("_GroundColor",ColorHex("514250"));
        EditorUtility.SetDirty(sky);
        previous.name="Sol de tarde";
        sun.type=LightType.Directional;
        sun.useColorTemperature=false;
        sun.color=ColorHex("FFD4A1");
        sun.intensity=0.82f;
        sun.transform.rotation=Quaternion.Euler(22,-32,0);
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=0.78f;
        RenderSettings.sun=sun;
        RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=ColorHex("858B9E");
        RenderSettings.ambientEquatorColor=ColorHex("676273");
        RenderSettings.ambientGroundColor=ColorHex("463C42");
        RenderSettings.reflectionIntensity=0.42f;
        var fill=new GameObject("Relleno suave de la mina");
        Undo.RegisterCreatedObjectUndo(fill,"Añadir luz de relleno");
        fill.transform.position=Vector3.Lerp(rig.position,marker.position,0.45f)+Vector3.up*2.65f;
        var light=fill.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=ColorHex("FFD5A9");
        light.intensity=2.3f;
        light.range=13;
        light.shadows=LightShadows.None;
        light.lightmapBakeType=LightmapBakeType.Realtime;
        DynamicGI.UpdateEnvironment();
        Selection.activeGameObject=previous;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("No se pudo guardar la luz de tarde.");
        Debug.Log($"[Luz473] Luz de tarde guardada. Sol {sun.intensity}, relleno {light.intensity}, alcance {light.range} m, posición {fill.transform.position}.");
    }
}
