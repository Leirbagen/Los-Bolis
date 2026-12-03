using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TransicionNivel : MonoBehaviour
{
    [Header("Escena de destino")]
    [SerializeField] private string nombreEscenaDestino;

    [Header("Fundido a negro")]
    [SerializeField] private CanvasGroup canvasGroupFundido;
    [SerializeField, Min(0f)] private float duracionFundido = 1f;

    [Header("Sistemas a bloquear durante la transición")]
    [SerializeField] private PausaInventario pausaInventario;
    [SerializeField] private MenuInventarioUI menuInventario;

    private static bool restablecerTimeScalePendiente;

    private Coroutine corutinaTransicion;
    private bool enTransicion;
    private bool cargaEscenaIniciada;
    private bool nivelCompletado;
    private TMP_Text textoNivelCompletado;

    private float timeScalePrevio = 1f;
    private bool pausaIniciadaPorTransicion;
    private bool menuDeshabilitadoPorTransicion;
    private bool menuEstabaHabilitado;

    private float alphaPrevio;
    private bool blocksRaycastsPrevio;
    private bool interactablePrevio;
    private bool objetoFundidoEstabaActivo;

    public bool EnTransicion => enTransicion;
    public string NombreEscenaDestino => nombreEscenaDestino;

    private void OnValidate()
    {
        if (duracionFundido < 0f)
        {
            duracionFundido = 0f;
        }
    }

    private void Awake()
    {
        ResolverReferenciasOpcionales();
        InicializarPanelFundidoInactivo();
    }

    private void OnEnable()
    {
        GameManager.OnMuerteGlobal += ManejarMuerteGlobal;
    }

    private void ManejarMuerteGlobal()
    {
        if (enTransicion && !cargaEscenaIniciada && !nivelCompletado)
        {
            AbortarYRestaurar();
        }
    }

    private void OnDisable()
    {
        GameManager.OnMuerteGlobal -= ManejarMuerteGlobal;
        if (enTransicion && !cargaEscenaIniciada)
        {
            AbortarYRestaurar();
        }
    }

    private void OnDestroy()
    {
        GameManager.OnMuerteGlobal -= ManejarMuerteGlobal;
        if (enTransicion && !cargaEscenaIniciada)
        {
            AbortarYRestaurar();
        }
    }

    public bool IntentarIniciarTransicion()
    {
        if (enTransicion || !isActiveAndEnabled)
        {
            return false;
        }

        ResolverReferenciasOpcionales();

        if (!ValidarConfiguracionEscena(out string escenaLimpia))
        {
            return false;
        }

        if (menuInventario != null && (menuInventario.MenuAbierto || menuInventario.TransferenciaPendiente))
        {
            return false;
        }

        if (pausaInventario != null && pausaInventario.EstaPausado)
        {
            return false;
        }

        enTransicion = true;
        cargaEscenaIniciada = false;
        nivelCompletado = false;

        AsegurarPanelFundido();
        BloquearJuegoEInventario();
        corutinaTransicion = StartCoroutine(EjecutarTransicionCoroutine(escenaLimpia));
        return true;
    }

    private bool ValidarConfiguracionEscena(out string escenaLimpia)
    {
        escenaLimpia = string.IsNullOrWhiteSpace(nombreEscenaDestino)
            ? string.Empty
            : nombreEscenaDestino.Trim();

        if (string.IsNullOrEmpty(escenaLimpia))
        {
            return true;
        }

        if (!Application.CanStreamedLevelBeLoaded(escenaLimpia))
        {
            Debug.LogError($"[TransicionNivel] La escena '{escenaLimpia}' no se puede cargar. Verifica el nombre y agrégala a Build Profiles / Build Settings.", this);
            return false;
        }

        return true;
    }

    private void BloquearJuegoEInventario()
    {
        timeScalePrevio = Time.timeScale;
        pausaIniciadaPorTransicion = false;
        menuDeshabilitadoPorTransicion = false;

        if (canvasGroupFundido != null)
        {
            objetoFundidoEstabaActivo = canvasGroupFundido.gameObject.activeSelf;
            alphaPrevio = canvasGroupFundido.alpha;
            blocksRaycastsPrevio = canvasGroupFundido.blocksRaycasts;
            interactablePrevio = canvasGroupFundido.interactable;
        }

        if (menuInventario != null)
        {
            menuEstabaHabilitado = menuInventario.enabled;
            if (menuInventario.enabled)
            {
                menuInventario.enabled = false;
                menuDeshabilitadoPorTransicion = true;
            }
        }

        if (pausaInventario != null)
        {
            pausaInventario.Pausar();
            pausaIniciadaPorTransicion = true;
        }
        else
        {
            Debug.LogWarning("[TransicionNivel] No hay PausaInventario asignado; solo se detendrá Time.timeScale.", this);
            Time.timeScale = 0f;
        }
    }

    private IEnumerator EjecutarTransicionCoroutine(string escenaLimpia)
    {
        if (canvasGroupFundido != null)
        {
            canvasGroupFundido.gameObject.SetActive(true);
            canvasGroupFundido.blocksRaycasts = true;
            canvasGroupFundido.interactable = false;

            if (duracionFundido <= 0f)
            {
                canvasGroupFundido.alpha = 1f;
            }
            else
            {
                float tiempoTranscurrido = 0f;
                float alphaInicial = canvasGroupFundido.alpha;

                while (tiempoTranscurrido < duracionFundido)
                {
                    tiempoTranscurrido += Time.unscaledDeltaTime;
                    float progreso = Mathf.Clamp01(tiempoTranscurrido / duracionFundido);
                    canvasGroupFundido.alpha = Mathf.Lerp(alphaInicial, 1f, progreso);
                    yield return null;
                }

                canvasGroupFundido.alpha = 1f;
            }
        }
        else if (duracionFundido > 0f)
        {
            yield return new WaitForSecondsRealtime(duracionFundido);
        }

        if (string.IsNullOrEmpty(escenaLimpia))
        {
            MostrarNivelCompletado();
            nivelCompletado = true;
            corutinaTransicion = null;
            yield break;
        }

        RegistrarRestablecimientoTimeScale();
        cargaEscenaIniciada = true;

        AsyncOperation operacion = null;
        try
        {
            operacion = SceneManager.LoadSceneAsync(escenaLimpia, LoadSceneMode.Single);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TransicionNivel] Excepción al cargar la escena '{escenaLimpia}': {ex.Message}", this);
        }

        if (operacion == null)
        {
            CancelarRestablecimientoTimeScale();
            cargaEscenaIniciada = false;
            Debug.LogError($"[TransicionNivel] SceneManager.LoadSceneAsync devolvió null para '{escenaLimpia}'. Restaurando estado del juego.", this);
            RestaurarEstadoAnterior();
            yield break;
        }

        operacion.allowSceneActivation = false;
        while (operacion.progress < 0.9f)
        {
            yield return null;
        }

        Time.timeScale = 1f;
        operacion.allowSceneActivation = true;

        while (!operacion.isDone)
        {
            yield return null;
        }
    }

    private void AbortarYRestaurar()
    {
        if (corutinaTransicion != null)
        {
            StopCoroutine(corutinaTransicion);
            corutinaTransicion = null;
        }

        CancelarRestablecimientoTimeScale();
        RestaurarEstadoAnterior();
    }

    private void RestaurarEstadoAnterior()
    {
        if (textoNivelCompletado != null)
        {
            textoNivelCompletado.gameObject.SetActive(false);
        }

        if (pausaIniciadaPorTransicion)
        {
            pausaIniciadaPorTransicion = false;
            if (pausaInventario != null && pausaInventario.EstaPausado)
            {
                pausaInventario.Reanudar();
            }
        }

        if (menuDeshabilitadoPorTransicion)
        {
            menuDeshabilitadoPorTransicion = false;
            if (menuInventario != null)
            {
                menuInventario.enabled = menuEstabaHabilitado;
            }
        }

        if (canvasGroupFundido != null)
        {
            canvasGroupFundido.alpha = alphaPrevio;
            canvasGroupFundido.blocksRaycasts = blocksRaycastsPrevio;
            canvasGroupFundido.interactable = interactablePrevio;
            canvasGroupFundido.gameObject.SetActive(objetoFundidoEstabaActivo);
        }

        Time.timeScale = timeScalePrevio;
        enTransicion = false;
        cargaEscenaIniciada = false;
        nivelCompletado = false;
        corutinaTransicion = null;
    }

    private void AsegurarPanelFundido()
    {
        if (canvasGroupFundido != null) return;

        // Permite usar la salida incluso si su prefab no tiene un panel enlazado.
        GameObject raiz = new GameObject("CanvasFundido", typeof(RectTransform), typeof(Canvas));
        raiz.transform.SetParent(transform, false);
        Canvas canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        GameObject panel = new GameObject("Panel_FundidoNegro", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(raiz.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = Color.black;
        canvasGroupFundido = panel.GetComponent<CanvasGroup>();
        InicializarPanelFundidoInactivo();
    }

    private void MostrarNivelCompletado()
    {
        if (textoNivelCompletado == null)
        {
            GameObject texto = new GameObject("TextoNivelCompletado", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = texto.GetComponent<RectTransform>();
            rect.SetParent(canvasGroupFundido.transform, false);
            rect.anchorMin = new Vector2(0.1f, 0.1f);
            rect.anchorMax = new Vector2(0.9f, 0.9f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            textoNivelCompletado = texto.GetComponent<TextMeshProUGUI>();
            textoNivelCompletado.text = "Nivel completado";
            textoNivelCompletado.alignment = TextAlignmentOptions.Center;
            textoNivelCompletado.color = Color.white;
            textoNivelCompletado.fontSize = 48f;
            textoNivelCompletado.enableAutoSizing = true;
            textoNivelCompletado.fontSizeMin = 18f;
            textoNivelCompletado.fontSizeMax = 48f;
            textoNivelCompletado.raycastTarget = false;
        }
        textoNivelCompletado.gameObject.SetActive(true);
    }

    private void InicializarPanelFundidoInactivo()
    {
        if (canvasGroupFundido == null)
        {
            return;
        }

        canvasGroupFundido.alpha = 0f;
        canvasGroupFundido.blocksRaycasts = false;
        canvasGroupFundido.interactable = false;
    }

    private void ResolverReferenciasOpcionales()
    {
        if (pausaInventario == null)
        {
            pausaInventario = GetComponent<PausaInventario>();
            if (pausaInventario == null)
            {
                pausaInventario = FindFirstObjectByType<PausaInventario>();
            }
        }

        if (menuInventario == null)
        {
            menuInventario = GetComponent<MenuInventarioUI>();
            if (menuInventario == null)
            {
                menuInventario = FindFirstObjectByType<MenuInventarioUI>();
            }
        }
    }

    private static void RegistrarRestablecimientoTimeScale()
    {
        if (restablecerTimeScalePendiente)
        {
            return;
        }

        restablecerTimeScalePendiente = true;
        SceneManager.sceneLoaded += AlCargarSiguienteEscena;
    }

    private static void CancelarRestablecimientoTimeScale()
    {
        if (!restablecerTimeScalePendiente)
        {
            return;
        }

        SceneManager.sceneLoaded -= AlCargarSiguienteEscena;
        restablecerTimeScalePendiente = false;
    }

    private static void AlCargarSiguienteEscena(Scene escena, LoadSceneMode modo)
    {
        SceneManager.sceneLoaded -= AlCargarSiguienteEscena;
        restablecerTimeScalePendiente = false;
        Time.timeScale = 1f;
    }
}
