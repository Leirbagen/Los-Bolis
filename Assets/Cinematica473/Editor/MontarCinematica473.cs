using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal static class MontarCinematica473
{
    const string Folder = "Assets/Cinematica473";
    const string Model = Folder + "/Mina473.fbx";
    const string Sequence = Folder + "/Mina473.playable";
    const string RootName = "Cinemática 473";
    [Serializable] class MaterialList { public Entry[] materials; }
    [Serializable] class Entry {
        public string id, label, texture;
        public float r,g,b,alpha,metal,rough,emit,er,eg,eb;
        public bool cutout;
    }
    [Serializable] class SequenceData { public float fps; public Shot[] shots; }
    [Serializable] class Shot { public string camera; public float fov,near,far; public Anchor[] anchors; }
    [Serializable] class Anchor { public string name; public float x,y,z; }

    [InitializeOnLoadMethod]
    static void OnLoad() {
        EditorApplication.delayCall += () => {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Model) && !AssetDatabase.LoadAssetAtPath<TimelineAsset>(Sequence)
                && SceneManager.GetActiveScene().path == "Assets/Scenes/SampleScene.unity") Assemble();
        };
    }
    [MenuItem("Tools/Cinemática 473/Montar en la escena activa")]
    static void Assemble() {
        var scene = SceneManager.GetActiveScene();
        if (scene.GetRootGameObjects().Any(g => g.name == RootName)) return;
        var materials = JsonUtility.FromJson<MaterialList>(File.ReadAllText(Folder + "/Materiales.json")).materials;
        var sequence = JsonUtility.FromJson<SequenceData>(File.ReadAllText(Folder + "/Secuencia.json"));
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.importCameras = true;
        importer.importLights = false;
        importer.isReadable = false;
        importer.globalScale = 1;
        importer.useFileScale = true;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        importer.animationPositionError = 0.1f;
        importer.animationRotationError = 0.1f;
        importer.animationScaleError = 0.1f;
        importer.importAnimation = true;
        importer.optimizeMeshPolygons = true;
        importer.optimizeMeshVertices = true;
        if (!AssetDatabase.IsValidFolder(Folder + "/Materiales")) AssetDatabase.CreateFolder(Folder, "Materiales");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var e in materials) {
            var path = Folder + "/Materiales/" + e.id + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Texturas/" + (string.IsNullOrEmpty(e.texture)? e.id:e.texture) + ".png");
            m.SetTexture("_BaseMap",texture);
            var baseColor = new Color(e.r,e.g,e.b,e.alpha);
            m.SetColor("_BaseColor",QualitySettings.activeColorSpace == ColorSpace.Linear ? baseColor.gamma : baseColor);
            m.SetFloat("_Metallic", e.metal);
            m.SetFloat("_Smoothness",1 - e.rough);
            m.SetFloat("_Cull",(float)CullMode.Off);
            if (e.alpha < .999f) {
                m.SetFloat("_Surface",1); m.SetFloat("_Blend",0); m.SetFloat("_ZWrite",0);
                m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType","Transparent"); m.renderQueue=3000;
            }
            if (e.cutout) {m.SetFloat("_AlphaClip",1);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;}
            if (e.emit>0) {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",new Color(e.er,e.eg,e.eb)*e.emit);
            }
            EditorUtility.SetDirty(m);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),e.id),m);
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var motion = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var root = new GameObject(RootName);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
        var animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var director = root.AddComponent<PlayableDirector>();
        var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(Sequence);
        if (!timeline) {
            timeline=ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline,Sequence);
        }
        director.playableAsset=timeline;
        director.extrapolationMode=DirectorWrapMode.Hold;
        director.playOnAwake=true;
        timeline.editorSettings.frameRate=sequence.fps;
        var track=timeline.CreateTrack<AnimationTrack>(null,"Animación de la mina");
        track.trackOffset=TrackOffset.ApplySceneOffsets;
        var body=track.CreateClip(motion);
        body.start=0;
        body.duration=sequence.shots.Length/(double)sequence.fps;
        director.SetGenericBinding(track,animator);
        var transforms=model.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        var cameras=new Dictionary<string,Camera>();
        foreach (var source in model.GetComponentsInChildren<Camera>(true)) source.enabled=false;
        for (int first=0;first<sequence.shots.Length;) {
            var shot=sequence.shots[first];
            int end=first+1;
            while(end<sequence.shots.Length && sequence.shots[end].camera==shot.camera)end++;
            var go=new GameObject("Plano "+shot.camera);
            go.transform.SetParent(transforms[shot.camera],false);
            var cam=go.AddComponent<Camera>();
            cam.usePhysicalProperties=false;
            cam.fieldOfView=shot.fov;
            cam.nearClipPlane=shot.near;
            cam.farClipPlane=shot.far;
            go.tag="MainCamera"; go.AddComponent<AudioListener>();
            cameras[shot.camera]=cam;
            var cut=timeline.CreateTrack<ActivationTrack>(null,shot.camera);
            cut.postPlaybackState=ActivationTrack.PostPlaybackState.LeaveAsIs;
            var span=cut.CreateDefaultClip();
            span.start=first/(double)sequence.fps;
            span.duration=(end-first)/(double)sequence.fps;
            director.SetGenericBinding(cut,go);
            first=end;
        }
        var defaultCam=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Main Camera" && g.GetComponent<Camera>());
        if(defaultCam)defaultCam.SetActive(false);
        EditorUtility.SetDirty(timeline);AssetDatabase.SaveAssets();
        director.RebuildGraph();
        float maxDepth=0,maxScreen=0;
        for(int i=0;i<sequence.shots.Length;i++) {
            var shot=sequence.shots[i];
            if(shot.anchors==null)continue;
            director.time=i/(double)sequence.fps+0.000001;
            director.Evaluate();
            var cam=cameras[shot.camera];cam.aspect=16f/9;
            foreach(var a in shot.anchors) {
                if(a.z<1 || !transforms.TryGetValue(a.name,out var anchor))continue;
                var point=cam.WorldToViewportPoint(anchor.position);
                maxDepth=Mathf.Max(maxDepth,Mathf.Abs(point.z-a.z));
                maxScreen=Mathf.Max(maxScreen,Vector2.Distance(new Vector2(a.x,a.y),new Vector2(point.x,point.y)));
                if(a.name=="rieles")Debug.Log($"[473] Frame {i+1} {shot.camera} active={cam.isActiveAndEnabled} ref=({a.x:F3},{a.y:F3},{a.z:F3}) unity={point:F3}");
            }
            cam.ResetAspect();
        }
        director.time=0;director.Evaluate();
        foreach(var c in cameras)c.Value.gameObject.SetActive(c.Key==sequence.shots[0].camera);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        foreach(var cam in model.GetComponentsInChildren<Camera>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(cam);
        Selection.activeGameObject=root;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var renderers=model.GetComponentsInChildren<Renderer>(true);
        Debug.Log($"[473] LISTO {scene.path} | {renderers.Length} renderers | {cameras.Count} cámaras | {motion.length:F3}s | {materials.Length} materiales | error profundidad {maxDepth:F4} m | error encuadre {maxScreen:F5} | materiales externos {renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m && AssetDatabase.GetAssetPath(m).EndsWith(".mat")).Distinct().Count()}");
    }
}

