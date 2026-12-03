#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Montaje y comprobaciones del final de nivel. No se incluye en el juego.
[InitializeOnLoad]
public static class FinalNivelMontajeEditor
{
    private const string Prefab = "Assets/Prefabs/Nivel/SalidaNivel.prefab";
    private const string Destino = "Assets/Scenes/Nivel2.unity";
    private const string PruebaPendiente = "LosBolis.FinalNivel.PruebaPendiente";
    private const string PruebaCarga = "LosBolis.FinalNivel.PruebaCarga";
    private static readonly string Trabajo = Path.GetFullPath("Library/FinalNivelMontaje");
    private static readonly List<string> Comprobaciones = new List<string>();
    private static double siguienteRevision;
    private static int fase = -1;
    private static int siguienteFrame;
    private static double inicio;
    private static GameObject salidaPrueba;
    private static ZonaSalidaNivel zona;
    private static TransicionNivel transicion;
    private static CanvasGroup fundido;
    private static GameObject[] personajes;
    private static MenuInventarioUI menu;
    private static PausaInventario pausa;
    private static readonly Vector3 OrigenPrueba = new Vector3(1000, 100, 1000);

    [Serializable] private class Solicitud { public string accion = ""; public string escena = ""; }
    [Serializable] private class Resultado
    {
        public bool correcto;
        public string accion;
        public string escena;
        public string detalle;
        public string[] comprobaciones;
    }

    static FinalNivelMontajeEditor()
    {
        EditorApplication.update += Revisar;
        EditorApplication.playModeStateChanged += CambioPlay;
    }

    [MenuItem("Tools/Los Bolis/Nivel/Montar salida y fundido negro")]
    public static void Montar()
    {
        Exigir(!EditorApplication.isPlayingOrWillChangePlaymode, "Montaje fuera de Play");
        Scene escena = SceneManager.GetActiveScene();
        Exigir(!string.IsNullOrEmpty(escena.path), "Escena guardada");
        GameManager gm = Buscar<GameManager>(escena).Single();
        Exigir(gm.armaduras != null && gm.armaduras.Length == 3 && gm.armaduras.All(p => p != null && p.GetComponent<SkeletonHealth>() != null)
            && gm.armaduras.Distinct().Count() == 3, "Tres personajes distintos con salud");
        MenuInventarioUI menuEscena = Buscar<MenuInventarioUI>(escena).Single();
        PausaInventario pausaEscena = menuEscena.GetComponent<PausaInventario>();
        Exigir(pausaEscena != null, "PausaInventario disponible");
        Exigir(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destino) != null, "Nivel2 existe");
        Directory.CreateDirectory(Trabajo);
        EditorSceneManager.SaveScene(escena);
        Respaldar(escena.path);
        Respaldar("ProjectSettings/EditorBuildSettings.asset");
        Respaldar(Prefab);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Montar salida y fundido negro");

        GameObject raiz = escena.GetRootGameObjects().FirstOrDefault(r => r.name == "ZonaFinal_Nivel");
        if (raiz == null)
        {
            TransicionNivel existente = Buscar<TransicionNivel>(escena).SingleOrDefault();
            raiz = existente != null ? existente.gameObject : new GameObject("ZonaFinal_Nivel");
            if (existente == null) Undo.RegisterCreatedObjectUndo(raiz, "Crear salida del nivel");
        }
        Undo.RegisterFullObjectHierarchyUndo(raiz, "Conectar salida");
        BoxCollider box = Obtener<BoxCollider>(raiz);
        box.isTrigger = true;
        if (box.size.sqrMagnitude < 0.01f) box.size = new Vector3(3, 2, 3);
        Rigidbody cuerpo = Obtener<Rigidbody>(raiz);
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.constraints = RigidbodyConstraints.FreezeAll;
        ZonaSalidaNivel zonaEscena = Obtener<ZonaSalidaNivel>(raiz);
        TransicionNivel transicionEscena = Obtener<TransicionNivel>(raiz);
        Canvas hud = Buscar<Canvas>(escena).Single(c => c.name == "HUD");
        Transform panelExistente = hud.transform.Find("Panel_FundidoNegro");
        GameObject panel;
        if (panelExistente != null) panel = panelExistente.gameObject;
        else
        {
            panel = new GameObject("Panel_FundidoNegro", typeof(RectTransform));
            panel.transform.SetParent(hud.transform, false);
            Undo.RegisterCreatedObjectUndo(panel, "Crear panel negro");
        }
        Undo.RegisterFullObjectHierarchyUndo(panel, "Configurar fundido negro");
        CanvasGroup grupo = ConfigurarPanel(panel);
        Canvas canvasSuperior = Obtener<Canvas>(panel);
        canvasSuperior.overrideSorting = true;
        canvasSuperior.sortingOrder = 32760;
        panel.transform.SetAsLastSibling();
        Conectar(zonaEscena, transicionEscena, grupo, menuEscena, pausaEscena);

        // El asset tiene su propio Canvas; no guarda referencias al HUD de esta escena.
        Carpeta("Assets/Prefabs/Nivel");
        GameObject copia = Object.Instantiate(raiz);
        try
        {
            copia.name = "SalidaNivel";
            copia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameObject canvasObjeto = new GameObject("CanvasFundido", typeof(RectTransform), typeof(Canvas));
            canvasObjeto.transform.SetParent(copia.transform, false);
            Canvas canvas = canvasObjeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            GameObject panelPrefab = new GameObject("Panel_FundidoNegro", typeof(RectTransform));
            panelPrefab.transform.SetParent(canvasObjeto.transform, false);
            CanvasGroup grupoPrefab = ConfigurarPanel(panelPrefab);
            Conectar(copia.GetComponent<ZonaSalidaNivel>(), copia.GetComponent<TransicionNivel>(), grupoPrefab, null, null);
            PrefabUtility.SaveAsPrefabAsset(copia, Prefab);
        }
        finally { Object.DestroyImmediate(copia); }

        var escenasBuild = EditorBuildSettings.scenes.ToList();
        foreach (string ruta in new[] { escena.path, Destino })
        {
            int indice = escenasBuild.FindIndex(e => e.path == ruta);
            if (indice < 0) escenasBuild.Add(new EditorBuildSettingsScene(ruta, true));
            else escenasBuild[indice] = new EditorBuildSettingsScene(ruta, true);
        }
        EditorBuildSettings.scenes = escenasBuild.ToArray();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Validar();
        Selection.activeGameObject = raiz;
        SceneView.lastActiveSceneView?.Frame(new Bounds(raiz.transform.position, Vector3.one * 5), false);
        Escribir(true, "montar", "Salida y fundido negro conectados; destino Nivel2; prefab reutilizable guardado.");
        Debug.Log("[FinalNivel] Salida y fundido negro configurados. Destino: Nivel2.", raiz);
    }

    private static CanvasGroup ConfigurarPanel(GameObject panel)
    {
        panel.SetActive(true);
        RectTransform rect = panel.GetComponent<RectTransform>();
        Exigir(rect != null, "Panel con RectTransform");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        Image imagen = Obtener<Image>(panel);
        imagen.sprite = null;
        imagen.color = Color.black;
        imagen.raycastTarget = true;
        CanvasGroup grupo = Obtener<CanvasGroup>(panel);
        grupo.alpha = 0;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        return grupo;
    }

    private static void Conectar(ZonaSalidaNivel salida, TransicionNivel cambio, CanvasGroup grupo, MenuInventarioUI inventario, PausaInventario pausaActual)
    {
        var datosZona = new SerializedObject(salida);
        Asignar(datosZona, "transicionNivel", cambio);
        Asignar(datosZona, "menuInventario", inventario);
        Asignar(datosZona, "pausaInventario", pausaActual);
        Asignar(datosZona, "textoProgreso", null);
        datosZona.ApplyModifiedPropertiesWithoutUndo();
        var datosCambio = new SerializedObject(cambio);
        datosCambio.FindProperty("nombreEscenaDestino").stringValue = "Nivel2";
        datosCambio.FindProperty("duracionFundido").floatValue = 1;
        Asignar(datosCambio, "canvasGroupFundido", grupo);
        Asignar(datosCambio, "menuInventario", inventario);
        Asignar(datosCambio, "pausaInventario", pausaActual);
        datosCambio.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Los Bolis/Nivel/Validar salida")]
    public static void Validar()
    {
        Scene escena = SceneManager.GetActiveScene();
        ZonaSalidaNivel salida = Buscar<ZonaSalidaNivel>(escena).Single();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        Exigir(prefab != null, "SalidaNivel.prefab existe");
        foreach (ZonaSalidaNivel z in new[] { salida, prefab.GetComponent<ZonaSalidaNivel>() })
        {
            bool asset = EditorUtility.IsPersistent(z);
            BoxCollider box = z.GetComponent<BoxCollider>();
            Rigidbody rb = z.GetComponent<Rigidbody>();
            Exigir(box != null && box.isTrigger && rb != null && rb.isKinematic && !rb.useGravity, "Trigger y Rigidbody configurados en " + (asset ? "prefab" : "escena"));
            var datosZona = new SerializedObject(z);
            TransicionNivel t = (TransicionNivel)datosZona.FindProperty("transicionNivel").objectReferenceValue;
            Exigir(t != null && t.gameObject == z.gameObject, "Transicion interna conectada");
            Exigir(datosZona.FindProperty("textoProgreso").objectReferenceValue == null, "Sin texto de progreso en pantalla");
            var datosCambio = new SerializedObject(t);
            CanvasGroup grupo = (CanvasGroup)datosCambio.FindProperty("canvasGroupFundido").objectReferenceValue;
            Exigir(grupo != null && grupo.alpha == 0 && !grupo.blocksRaycasts, "Fundido transparente y sin bloquear al inicio");
            Image imagen = grupo.GetComponent<Image>();
            RectTransform rect = grupo.GetComponent<RectTransform>();
            Exigir(imagen != null && imagen.color == Color.black && imagen.sprite == null && rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one
                && rect.offsetMin == Vector2.zero && rect.offsetMax == Vector2.zero, "Panel negro cubre toda la pantalla");
            Exigir(grupo.GetComponentInChildren<TMPro.TMP_Text>(true) == null && grupo.GetComponentInChildren<Button>(true) == null, "Fundido sin textos ni botones");
            Exigir(string.IsNullOrWhiteSpace(t.NombreEscenaDestino)
                || Application.CanStreamedLevelBeLoaded(t.NombreEscenaDestino.Trim()),
                "Destino cargable o vacío para mostrar Nivel completado");
            Exigir(datosCambio.FindProperty("duracionFundido").floatValue >= 0f, "Duracion del fundido válida");
            if (asset)
            {
                Exigir(grupo.transform.IsChildOf(z.transform), "Canvas y panel pertenecen al prefab");
                Exigir(datosZona.FindProperty("menuInventario").objectReferenceValue == null && datosZona.FindProperty("pausaInventario").objectReferenceValue == null
                    && datosCambio.FindProperty("menuInventario").objectReferenceValue == null && datosCambio.FindProperty("pausaInventario").objectReferenceValue == null, "Prefab sin referencias a objetos de otra escena");
            }
            else
            {
                Exigir(datosCambio.FindProperty("menuInventario").objectReferenceValue != null && datosCambio.FindProperty("pausaInventario").objectReferenceValue != null, "Inventario y pausa de la escena conectados");
            }
        }
        foreach (string ruta in new[] { escena.path })
            Exigir(EditorBuildSettings.scenes.Any(e => e.enabled && e.path == ruta), "Escena incluida en compilacion: " + ruta);
    }

    private static void Inspeccionar()
    {
        Scene escena = SceneManager.GetActiveScene();
        foreach (ZonaSalidaNivel z in Buscar<ZonaSalidaNivel>(escena)) Comprobaciones.Add("Zona existente: " + z.name);
        foreach (TransicionNivel t in Buscar<TransicionNivel>(escena)) Comprobaciones.Add("Transicion existente: " + t.name);
        foreach (Canvas c in Buscar<Canvas>(escena)) Comprobaciones.Add("Canvas: " + c.name + ", orden=" + c.sortingOrder);
        foreach (GameObject p in Buscar<GameManager>(escena).Single().armaduras) Comprobaciones.Add("Personaje: " + p.name + " " + p.transform.position.ToString("F2"));
        Escribir(true, "inspeccionar", "Escena inspeccionada.");
    }

    private static void Revisar()
    {
        if (EditorApplication.isPlaying) { if (fase >= 0) PasoPrueba(); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < siguienteRevision) return;
        siguienteRevision = EditorApplication.timeSinceStartup + 0.5;
        string archivo = Path.Combine(Trabajo, "solicitud.json");
        if (!File.Exists(archivo)) return;
        Solicitud solicitud = JsonUtility.FromJson<Solicitud>(File.ReadAllText(archivo));
        File.Delete(archivo);
        Comprobaciones.Clear();
        try
        {
            Exigir(SceneManager.GetActiveScene().path == solicitud.escena, "La escena abierta coincide con la solicitud");
            switch (solicitud.accion)
            {
                case "inspeccionar": Inspeccionar(); break;
                case "montar": Montar(); break;
                case "validar": Validar(); Escribir(true, "validar", "Montaje validado."); break;
                case "probar":
                    Validar();
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    SessionState.SetBool(PruebaPendiente, true);
                    SessionState.SetBool(PruebaCarga, false);
                    EditorApplication.isPlaying = true;
                    break;
                case "probarCarga":
                    Validar();
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    SessionState.SetBool(PruebaPendiente, true);
                    SessionState.SetBool(PruebaCarga, true);
                    EditorApplication.isPlaying = true;
                    break;
                default: throw new InvalidOperationException("Accion desconocida.");
            }
        }
        catch (Exception error) { Escribir(false, solicitud.accion, error.ToString()); Debug.LogException(error); }
    }

    private static void CambioPlay(PlayModeStateChange cambio)
    {
        if (cambio == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PruebaPendiente, false))
        {
            fase = 0;
            siguienteFrame = Time.frameCount + 10;
            inicio = EditorApplication.timeSinceStartup;
            Comprobaciones.Clear();
        }
        if (cambio == PlayModeStateChange.ExitingPlayMode)
        {
            fase = -1;
            SessionState.SetBool(PruebaPendiente, false);
        }
    }

    private static void CrearSalidaPrueba(float duracion)
    {
        salidaPrueba = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), OrigenPrueba, Quaternion.identity);
        zona = salidaPrueba.GetComponent<ZonaSalidaNivel>();
        transicion = salidaPrueba.GetComponent<TransicionNivel>();
        salidaPrueba.GetComponent<BoxCollider>().size = Vector3.one * 4;
        var datos = new SerializedObject(transicion);
        datos.FindProperty("duracionFundido").floatValue = duracion;
        datos.ApplyModifiedPropertiesWithoutUndo();
        fundido = (CanvasGroup)datos.FindProperty("canvasGroupFundido").objectReferenceValue;
    }

    private static void Mover(int indice, bool dentro)
    {
        GameObject p = personajes[indice];
        CharacterController cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        Vector3 centro = OrigenPrueba + Vector3.right * (indice * 0.8f - 0.8f);
        if (!dentro) centro += Vector3.left * 15;
        p.transform.position = centro - p.transform.TransformVector(cc.center);
        cc.enabled = true;
        Physics.SyncTransforms();
    }

    private static void DeshabilitarControles(GameObject p)
    {
        foreach (MonoBehaviour componente in p.GetComponents<MonoBehaviour>())
            if (componente is ThirdPersonController || componente is AgilController || componente is RudoController || componente is FuerteController)
                componente.enabled = false;
    }

    private static void PasoPrueba()
    {
        // Punto de inspeccion visual del negro. La continuacion la controla esta herramienta.
        if (fase == 19)
        {
            string continuar = Path.Combine(Trabajo, "continuar.json");
            if (!File.Exists(continuar)) return;
            File.Delete(continuar);
            EditorApplication.isPaused = false;
            fase = 20;
            siguienteFrame = Time.frameCount;
            return;
        }
        if (Time.frameCount < siguienteFrame) return;
        try
        {
            if (EditorApplication.timeSinceStartup - inicio > 180) throw new TimeoutException("Prueba de final de nivel excedio el tiempo previsto.");
            switch (fase)
            {
                case 0:
                    Exigir(Application.CanStreamedLevelBeLoaded("Nivel2"), "Nivel2 puede cargarse en Play");
                    GameManager gm = GameManager.Instancia;
                    personajes = gm.armaduras;
                    menu = Object.FindFirstObjectByType<MenuInventarioUI>();
                    pausa = menu.GetComponent<PausaInventario>();
                    Exigir(personajes.Length == 3 && Keyboard.current != null, "Tres personajes y teclado disponibles en Play");
                    foreach (ZonaSalidaNivel z in Object.FindObjectsByType<ZonaSalidaNivel>(FindObjectsSortMode.None)) z.enabled = false;
                    foreach (TransicionNivel t in Object.FindObjectsByType<TransicionNivel>(FindObjectsSortMode.None)) t.enabled = false;
                    Time.timeScale = 1;
                    for (int i = 0; i < 3; i++) { DeshabilitarControles(personajes[i]); Mover(i, false); }
                    CrearSalidaPrueba(SessionState.GetBool(PruebaCarga, false) ? 1 : 10);
                    Tecla();
                    if (SessionState.GetBool(PruebaCarga, false))
                    {
                        fase = 15;
                        siguienteFrame = Time.frameCount + 3;
                        return;
                    }
                    break;
                case 1:
                    Exigir(zona.CantidadDentro == 0 && zona.CantidadNecesaria == 3 && !transicion.EnTransicion && fundido.alpha == 0 && !fundido.blocksRaycasts, "Salida vacia no finaliza ni tapa el juego");
                    Mover(0, true);
                    break;
                case 2:
                    Exigir(zona.CantidadDentro == 1 && !transicion.EnTransicion, "Un personaje no finaliza");
                    Mover(1, true);
                    break;
                case 3:
                    Exigir(zona.CantidadDentro == 2 && !transicion.EnTransicion, "Dos personajes no finalizan");
                    Mover(0, false);
                    break;
                case 4:
                    Exigir(zona.CantidadDentro == 1, "Salir de la zona elimina la presencia anterior");
                    GameObject extra = new GameObject("ColliderExtraPrueba");
                    extra.transform.SetParent(personajes[1].transform, false);
                    extra.transform.localPosition = personajes[1].GetComponent<CharacterController>().center;
                    extra.AddComponent<SphereCollider>().radius = 0.1f;
                    Physics.SyncTransforms();
                    break;
                case 5:
                    Exigir(zona.CantidadDentro == 1, "Dos colliders del mismo personaje cuentan una sola vez");
                    personajes[1].SetActive(false);
                    break;
                case 6:
                    Exigir(zona.CantidadDentro == 0, "Personaje desactivado deja de contar");
                    personajes[1].SetActive(true);
                    DeshabilitarControles(personajes[1]);
                    Mover(0, true); Mover(1, true);
                    personajes[2].GetComponent<SkeletonHealth>().vidas = 0;
                    Mover(2, true);
                    break;
                case 7:
                    Exigir(zona.CantidadDentro == 2 && zona.CantidadNecesaria == 3 && !transicion.EnTransicion, "Un personaje sin vidas no reduce los tres requeridos");
                    personajes[2].GetComponent<SkeletonHealth>().vidas = personajes[2].GetComponent<SkeletonHealth>().maxVidas;
                    Mover(2, false);
                    Tecla(Key.I);
                    break;
                case 8:
                    Exigir(menu.MenuAbierto && Time.timeScale == 0, "Inventario abierto durante la prueba");
                    Mover(2, true);
                    Tecla();
                    break;
                case 9:
                    Exigir(zona.CantidadDentro == 3 && !transicion.EnTransicion, "Tres dentro con inventario abierto esperan sin iniciar el final");
                    Tecla();
                    break;
                case 10: Tecla(Key.I); break;
                case 11:
                    Exigir(transicion.EnTransicion && Time.timeScale == 0 && pausa.EstaPausado && !menu.enabled && !GameManager.Instancia.enabled, "Cerrar inventario con tres dentro inicia fundido y bloquea juego e inventario");
                    Exigir(personajes.All(p => !p.GetComponent<ThirdPersonController>().enabled), "Los tres controladores permanecen detenidos");
                    Exigir(!transicion.IntentarIniciarTransicion(), "Una segunda solicitud no duplica la transicion");
                    Tecla();
                    transicion.enabled = false;
                    break;
                case 12:
                    Exigir(Time.timeScale == 1 && !pausa.EstaPausado && menu.enabled && GameManager.Instancia.enabled && fundido.alpha == 0 && !fundido.blocksRaycasts, "Interrumpir el fundido restaura controles, inventario y pantalla");
                    for (int i = 0; i < 3; i++) Mover(i, false);
                    Object.Destroy(salidaPrueba);
                    CrearSalidaPrueba(10);
                    break;
                case 13:
                    GameManager.Instancia.DispararMuerteGlobal();
                    Exigir(personajes.All(p => !p.activeInHierarchy), "La muerte global mantiene el comportamiento original");
                    break;
                case 14:
                    Exigir(zona.CantidadNecesaria == 3 && !transicion.EnTransicion && personajes.All(p => !p.activeInHierarchy), "Tras muerte global no se declara victoria");
                    Escribir(true, "probar", "Pruebas de ocupacion, pausa, restauracion y muerte superadas. La carga se prueba en una sesion nueva.");
                    fase = -1;
                    EditorApplication.isPlaying = false;
                    return;
                case 15: Mover(0, true); Mover(1, true); break;
                case 16:
                    Exigir(zona.CantidadDentro == 2 && !transicion.EnTransicion, "Nueva salida espera al tercer personaje");
                    Mover(2, true);
                    break;
                case 17:
                    Exigir(transicion.EnTransicion && pausa.EstaPausado && !menu.enabled, "Tres vivos activan la transicion del prefab reutilizable");
                    break;
                case 18:
                    if (fundido != null && fundido.alpha < 1) { siguienteFrame = Time.frameCount; return; }
                    Exigir(fundido != null && fundido.alpha == 1 && fundido.blocksRaycasts && Time.timeScale == 0, "Fundido llega a negro completo usando tiempo sin escalar");
                    Canvas.ForceUpdateCanvases();
                    EditorApplication.isPaused = true;
                    Escribir(true, "negro", "Pausa de inspeccion visual: pantalla negra sin estadisticas. Esperando continuacion de la herramienta.");
                    fase = 19;
                    return;
                case 20:
                    if (SceneManager.GetActiveScene().path != Destino) { siguienteFrame = Time.frameCount; return; }
                    Exigir(Mathf.Approximately(Time.timeScale, 1), "Nivel2 se carga con Time.timeScale igual a 1");
                    Exigir(GameManager.Instancia != null && GameManager.Instancia.armaduras.All(p => p != null && p.activeInHierarchy), "La escena de destino tiene sus personajes activos");
                    Escribir(true, "probarCarga", "Fundido negro y carga real de Nivel2 superados. Cambios de prueba solo en Play.");
                    fase = -1;
                    EditorApplication.isPlaying = false;
                    return;
            }
            fase++;
            siguienteFrame = Time.frameCount + (fase == 18 ? 0 : 3);
        }
        catch (Exception error)
        {
            Escribir(false, "probar", error.ToString());
            Debug.LogException(error);
            fase = -1;
            EditorApplication.isPaused = false;
            EditorApplication.isPlaying = false;
        }
    }

    private static void Tecla(params Key[] teclas) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(teclas));
    private static T Obtener<T>(GameObject go) where T : Component
    {
        T componente = go.GetComponent<T>();
        return componente != null ? componente : Undo.AddComponent<T>(go);
    }
    private static IEnumerable<T> Buscar<T>(Scene escena) where T : Component => escena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
    private static void Asignar(SerializedObject datos, string campo, Object valor) => datos.FindProperty(campo).objectReferenceValue = valor;
    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
        Comprobaciones.Add(mensaje);
    }
    private static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
    private static void Respaldar(string ruta)
    {
        if (File.Exists(ruta)) File.Copy(ruta, Path.Combine(Trabajo, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Path.GetFileName(ruta)));
    }
    private static void Escribir(bool correcto, string accion, string detalle)
    {
        Directory.CreateDirectory(Trabajo);
        File.WriteAllText(Path.Combine(Trabajo, "resultado.json"), JsonUtility.ToJson(new Resultado {
            correcto = correcto, accion = accion, escena = SceneManager.GetActiveScene().path, detalle = detalle, comprobaciones = Comprobaciones.ToArray()
        }, true));
    }
}
#endif
