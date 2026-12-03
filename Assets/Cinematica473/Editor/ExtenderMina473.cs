using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

internal static class ExtenderMina473
{
    const string Base = "Assets/Cinematica473/";
    const string Original = Base + "Mina473.playable";
    const string Extendida = Base + "Mina473_26s.playable";
    const double Fps = 24;
    static readonly int[] Fuente = { 0, 239, 245, 250, 275, 300, 308, 357 };
    static readonly int[] Montaje = { 0, 239, 247, 257, 354, 438, 454, 624 };
    static readonly string[] Tramos = {"Inicio", "Transición I", "Transición II", "Salida de la mina", "Tercer plano", "Plano de paso", "Plano final"};

    [InitializeOnLoadMethod]
    static void AlImportar()
    {
        EditorApplication.delayCall += () => {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadMainAssetAtPath(Extendida)) return;
            if (SceneManager.GetActiveScene().path == "Assets/Scenes/SampleScene.unity") Extender();
        };
    }

    static double Mapear(double f, int[] desde, int[] hasta)
    {
        for (int i=1;i<desde.Length;i++)
            if (f<=desde[i]) return hasta[i-1]+(f-desde[i-1])*(hasta[i]-hasta[i-1])/(desde[i]-desde[i-1]);
        return hasta[hasta.Length-1];
    }

    class Muestra
    {
        public string camara;
        public Vector3[] posiciones;
        public Quaternion[] rotaciones;
    }

    static Muestra Muestrear(PlayableDirector director, Transform[] partes, Camera[] camaras, double frame)
    {
        director.time = frame / Fps;
        director.Evaluate();
        var camara = camaras.Single(c => c.isActiveAndEnabled);
        return new Muestra {camara=camara.name, posiciones=partes.Select(t=>t.position).ToArray(),
                            rotaciones=partes.Select(t=>t.rotation).ToArray()};
    }

    [MenuItem("Tools/Cinemática 473/Crear montaje de 26 segundos")]
    static void Extender()
    {
        var escena=SceneManager.GetActiveScene();
        var director=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PlayableDirector>(true))
            .SingleOrDefault(d=>AssetDatabase.GetAssetPath(d.playableAsset)==Original);
        if(!director || AssetDatabase.LoadMainAssetAtPath(Extendida)) return;
        var vieja=(TimelineAsset)director.playableAsset;
        if(Math.Abs(vieja.duration*Fps-357)>.01 || Math.Abs(vieja.editorSettings.frameRate-Fps)>.001)
            throw new InvalidOperationException("La duración de origen cambió.");
        var enlaces=vieja.GetOutputTracks().ToDictionary(t=>t.name,t=>director.GetGenericBinding(t));
        var partes=director.GetComponentsInChildren<Transform>(true);
        var camaras=director.GetComponentsInChildren<Camera>(true);
        var pruebas=new[]{0,120,234,235,238,239,246,247,256,257,310,353,354,405,437,438,453,454,535,623};
        var inicial=director.time;
        director.RebuildGraph();
        var muestras=pruebas.Select(f=>Muestrear(director,partes,camaras,Mapear(f,Montaje,Fuente)+1e-5)).ToArray();
        director.time=inicial; director.Evaluate();
        if (!AssetDatabase.CopyAsset(Original,Extendida)) throw new InvalidOperationException("Error al duplicar Timeline.");
        var nueva=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Extendida);
        try
        {
            var pista=nueva.GetOutputTracks().OfType<AnimationTrack>().Single();
            var primero=pista.GetClips().Single();
            var original=(AnimationPlayableAsset)primero.asset;
            var inicio=primero.clipIn;
            for(int i=0;i<Tramos.Length;i++)
            {
                var clip=i==0?primero:pista.CreateClip(original.clip);
                if(i>0) EditorUtility.CopySerialized(original,clip.asset);
                clip.start=Montaje[i]/Fps;
                clip.clipIn=inicio+Fuente[i]/Fps;
                clip.timeScale=(Fuente[i+1]-Fuente[i])/(double)(Montaje[i+1]-Montaje[i]);
                clip.duration=(Montaje[i+1]-Montaje[i])/Fps;
                clip.displayName=Tramos[i];
                EditorUtility.SetDirty(clip.asset);
            }
            EditorUtility.SetDirty(pista);
            foreach(var track in nueva.GetOutputTracks().OfType<ActivationTrack>())
            {
                var clip=track.GetClips().Single();
                var start=Mapear(Math.Round(clip.start*Fps),Fuente,Montaje);
                var end=Mapear(Math.Round(clip.end*Fps),Fuente,Montaje);
                clip.start=start/Fps;
                clip.duration=(end-start)/Fps;
                EditorUtility.SetDirty(track);
            }
            EditorUtility.SetDirty(nueva);
            AssetDatabase.SaveAssets();
            director.playableAsset=nueva;
            foreach(var t in nueva.GetOutputTracks())director.SetGenericBinding(t,enlaces[t.name]);
            director.RebuildGraph();
            float errorP=0,errorR=0;
            for(int i=0;i<pruebas.Length;i++)
            {
                var muestra=Muestrear(director,partes,camaras,pruebas[i]+1e-5);
                if(muestra.camara!=muestras[i].camara)throw new InvalidOperationException("Cámara distinta en "+pruebas[i]);
                for(int j=0;j<partes.Length;j++)
                {
                    errorP=Math.Max(errorP,Vector3.Distance(muestra.posiciones[j],muestras[i].posiciones[j]));
                    errorR=Math.Max(errorR,Quaternion.Angle(muestra.rotaciones[j],muestras[i].rotaciones[j]));
                }
            }
            if (Math.Abs(nueva.duration-26)>0.001 || errorP>0.02f || errorR>0.5f)
                throw new InvalidOperationException($"Verificación del montaje: {nueva.duration:F4}s, {errorP:F4} m, {errorR:F3} grados");
            director.time=0;director.Evaluate();
            EditorUtility.SetDirty(director);EditorSceneManager.MarkSceneDirty(escena);
            if(!EditorSceneManager.SaveScene(escena))throw new InvalidOperationException("No se pudo guardar la escena.");
            Selection.activeGameObject=director.gameObject;
            Debug.Log($"[473-26] Montaje guardado. {nueva.duration:F3} s, {pruebas.Length} fotogramas contrastados, {partes.Length} transformaciones, error máximo {errorP:F5} m / {errorR:F3} grados.");
        }
        catch
        {
            director.playableAsset=vieja;director.RebuildGraph();director.time=inicial;director.Evaluate();
            throw;
        }
    }
}
