#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Montaje de estos assets sin abrir, guardar ni cambiar escenas del usuario.
public static class ObjetosPrototipoEditor
{
    private const string Carpeta = "Assets/Materiales/ParedRompible";
    public const string RutaPared = "Assets/Prefabs/Mecanismos/ParedMetalicaRompible.prefab";

    [MenuItem("Tools/Los Bolis/Inventario/Conectar prefabs para soltar objetos")]
    public static void ConectarRecogibles()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:ItemDatos", new[] { "Assets/Datos/Items" }))
        {
            ItemDatos datos = AssetDatabase.LoadAssetAtPath<ItemDatos>(AssetDatabase.GUIDToAssetPath(guid));
            if (datos.PrefabRecogible != null) continue;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/" + datos.name + "Recogible.prefab");
            if (prefab == null || prefab.GetComponent<ItemRecogible>() == null)
                throw new InvalidOperationException("Falta el recogible de " + datos.name);
            var serializado = new SerializedObject(datos);
            serializado.FindProperty("prefabRecogible").objectReferenceValue = prefab.GetComponent<ItemRecogible>();
            serializado.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(datos);
        }
    }

    [MenuItem("Tools/Los Bolis/Bombas/Crear prefab pared metalica rompible")]
    public static void CrearPared()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaPared) != null) return;
        Directory.CreateDirectory(Carpeta);
        Directory.CreateDirectory(Path.GetDirectoryName(RutaPared));
        AssetDatabase.Refresh();
        Material acero = Material("Acero", new Color(0.5f, 0.56f, 0.62f), 0.45f);
        Material marco = Material("Marco", new Color(0.23f, 0.28f, 0.32f), 0.45f);
        Material grieta = Material("Grietas", new Color(0.025f, 0.035f, 0.04f), 0f);
        Material amarillo = Material("RayasAmarillas", new Color(0.95f, 0.75f, 0.14f), 0.45f);
        Material pernos = Material("Pernos", new Color(0.63f, 0.69f, 0.7f), 0.85f);
        GameObject raiz = new GameObject("ParedMetalicaRompible");
        try
        {
            raiz.AddComponent<DestructiblePorBomba>();
            BoxCollider solido = raiz.AddComponent<BoxCollider>();
            solido.center = new Vector3(0, 1.4f, 0);
            solido.size = new Vector3(3, 2.8f, 0.4f);
            Pieza(raiz.transform, "PlacaAcero", new Vector3(0, 1.4f, 0), new Vector3(2.8f, 2.6f, 0.3f), acero);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Pieza(raiz.transform, "MarcoLateral", new Vector3(lado * 1.44f, 1.4f, 0), new Vector3(0.12f, 2.8f, 0.4f), marco);
                Pieza(raiz.transform, "MarcoHorizontal", new Vector3(0, 1.4f + lado * 1.34f, 0), new Vector3(3, 0.12f, 0.4f), marco);
                float z = lado * 0.17f;
                foreach (float y in new[] { 0.25f, 2.55f })
                {
                    Pieza(raiz.transform, "BandaPeligro", new Vector3(0, y, z), new Vector3(2.7f, 0.19f, 0.025f), amarillo);
                    for (int i = 0; i < 11; i++)
                    {
                        Transform raya = Pieza(raiz.transform, "RayaDiagonal", new Vector3(-1.2f + i * 0.24f, y, z + lado * 0.02f),
                            new Vector3(0.1f, 0.21f, 0.012f), grieta);
                        raya.localRotation = Quaternion.Euler(0, 0, -35);
                    }
                }
                // Fractura irregular en X y ramificaciones, visible en ambas caras.
                Trazo(raiz.transform, z + lado * 0.025f, grieta, new Vector2(-1.12f, 2.29f), new Vector2(-0.76f, 2.07f), new Vector2(-0.59f, 1.78f), new Vector2(-0.21f, 1.61f), new Vector2(0.03f, 1.38f), new Vector2(0.41f, 1.16f), new Vector2(0.59f, 0.86f), new Vector2(1.08f, 0.52f));
                Trazo(raiz.transform, z + lado * 0.025f, grieta, new Vector2(1.09f, 2.27f), new Vector2(0.71f, 2.1f), new Vector2(0.57f, 1.81f), new Vector2(0.21f, 1.65f), new Vector2(0.03f, 1.38f), new Vector2(-0.32f, 1.18f), new Vector2(-0.57f, 0.82f), new Vector2(-1.09f, 0.5f));
                Trazo(raiz.transform, z + lado * 0.027f, grieta, new Vector2(-0.59f, 1.78f), new Vector2(-0.94f, 1.72f), new Vector2(-1.17f, 1.48f));
                Trazo(raiz.transform, z + lado * 0.027f, grieta, new Vector2(0.41f, 1.16f), new Vector2(0.94f, 1.21f), new Vector2(1.19f, 1.03f));
                foreach (float x in new[] { -1.43f, 1.43f })
                    foreach (float y in new[] { 0.08f, 0.75f, 2.05f, 2.72f })
                        Pieza(raiz.transform, "Perno", new Vector3(x, y, lado * 0.212f), new Vector3(0.055f, 0.055f, 0.025f), pernos);
            }
            PrefabUtility.SaveAsPrefabAsset(raiz, RutaPared);
        }
        finally { Object.DestroyImmediate(raiz); }
        AssetDatabase.SaveAssets();
    }

    private static Material Material(string nombre, Color color, float metalico)
    {
        string ruta = Carpeta + "/" + nombre + ".mat";
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal RenderPipeline/Lit") ?? Shader.Find("Standard"));
        material.name = nombre;
        material.color = color;
        material.SetFloat("_Metallic", metalico);
        material.SetFloat("_Smoothness", 0.35f);
        if (nombre == "Acero" || nombre == "Marco" || nombre == "RayasAmarillas")
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.12f);
        }
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    private static Transform Pieza(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        Object.DestroyImmediate(pieza.GetComponent<Collider>());
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        return pieza.transform;
    }

    private static void Trazo(Transform padre, float z, Material material, params Vector2[] puntos)
    {
        for (int i = 1; i < puntos.Length; i++)
        {
            Vector2 delta = puntos[i] - puntos[i - 1];
            Vector2 centro = (puntos[i] + puntos[i - 1]) * 0.5f;
            Transform segmento = Pieza(padre, "Grieta", new Vector3(centro.x, centro.y, z), new Vector3(delta.magnitude + 0.018f, 0.025f, 0.012f), material);
            segmento.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }

    [MenuItem("Tools/Los Bolis/Bombas/Validar pared y recogibles")]
    public static void Verificar()
    {
        GameObject pared = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPared);
        if (pared == null || pared.GetComponent<DestructiblePorBomba>() == null
            || pared.GetComponent<BoxCollider>() == null || pared.GetComponent<BoxCollider>().isTrigger)
            throw new InvalidOperationException("Pared incompleta.");
        foreach (string guid in AssetDatabase.FindAssets("t:ItemDatos", new[] { "Assets/Datos/Items" }))
        {
            ItemDatos datos = AssetDatabase.LoadAssetAtPath<ItemDatos>(AssetDatabase.GUIDToAssetPath(guid));
            if (datos.PrefabRecogible == null || datos.PrefabRecogible.ItemDatos != datos)
                throw new InvalidOperationException("Recogible incorrecto para " + datos.name);
        }
        Debug.Log("[ObjetosPrototipo] Pared rompible y prefabs recogibles conectados correctamente.");
    }
}
#endif
