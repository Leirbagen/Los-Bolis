using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaSalidaNivel : MonoBehaviour
{
    private const int CantidadPersonajesPorDefecto = 3;

    [Header("Referencias del sistema")]
    [SerializeField] private TransicionNivel transicionNivel;
    [SerializeField] private MenuInventarioUI menuInventario;
    [SerializeField] private PausaInventario pausaInventario;

    [Header("Progreso visual (opcional)")]
    [SerializeField] private TMP_Text textoProgreso;
    [SerializeField] private string etiquetaProgreso = "Salida";

    private readonly Dictionary<GameObject, HashSet<Collider>> collidersPorPersonaje =
        new Dictionary<GameObject, HashSet<Collider>>();

    private readonly List<GameObject> bufferPersonajesARemover = new List<GameObject>();
    private readonly List<Collider> bufferCollidersARemover = new List<Collider>();

    private BoxCollider boxCollider;
    private GameObject[] armadurasRegistradas;

    private int cantidadNecesaria = CantidadPersonajesPorDefecto;
    private int cantidadDentro;
    private int ultimoCantidadMostrada = -1;
    private int ultimoNecesariaMostrada = -1;

    private bool salidaCompletada;
    private bool bloqueoReintentoTrasFallo;
    private bool muerteGlobalOcurrida;
    private bool avisoArmadurasMostrado;

    public int CantidadDentro => cantidadDentro;
    public int CantidadNecesaria => cantidadNecesaria;

    private void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider>();
        if (boxCollider != null && !boxCollider.isTrigger)
        {
            Debug.LogWarning($"[ZonaSalidaNivel] El BoxCollider en '{name}' debe estar marcado como Is Trigger.", this);
        }

        ResolverReferenciasOpcionales();
    }

    private void OnEnable()
    {
        GameManager.OnMuerteGlobal += ManejarMuerteGlobal;
    }

    private void Start()
    {
        AsegurarArmaduras();
    }

    private void LateUpdate()
    {
        AsegurarArmaduras();
        // Comprobar la ocupacion real evita entradas antiguas tras teletransportes
        // y decisiones antes de procesar todos los Enter/Exit de un mismo frame.
        DetectarPersonajesInicialesEnZona();
        ActualizarEstadoSalida();
    }

    private void OnDisable()
    {
        GameManager.OnMuerteGlobal -= ManejarMuerteGlobal;
        collidersPorPersonaje.Clear();
        cantidadDentro = 0;
    }

    private void OnDestroy()
    {
        GameManager.OnMuerteGlobal -= ManejarMuerteGlobal;
    }

    private void OnTriggerEnter(Collider other)
    {
        RegistrarColliderSiEsPersonaje(other);
    }

    private void OnTriggerStay(Collider other)
    {
        RegistrarColliderSiEsPersonaje(other);
    }

    private void OnTriggerExit(Collider other)
    {
        QuitarColliderSiEsPersonaje(other);
    }

    private void ManejarMuerteGlobal()
    {
        muerteGlobalOcurrida = true;
        ActualizarEstadoSalida();
    }

    private void ResolverReferenciasOpcionales()
    {
        if (transicionNivel == null)
        {
            transicionNivel = GetComponent<TransicionNivel>();
            if (transicionNivel == null)
            {
                transicionNivel = FindFirstObjectByType<TransicionNivel>();
            }
        }

        if (menuInventario == null)
        {
            menuInventario = FindFirstObjectByType<MenuInventarioUI>();
        }

        if (pausaInventario == null)
        {
            pausaInventario = FindFirstObjectByType<PausaInventario>();
        }
    }

    private void AsegurarArmaduras()
    {
        if (armadurasRegistradas != null)
        {
            return;
        }

        GameManager manager = GameManager.Instancia;
        if (manager == null || manager.armaduras == null || manager.armaduras.Length == 0)
        {
            return;
        }

        var personajesUnicos = new HashSet<GameObject>(manager.armaduras);
        if (manager.armaduras.Length != CantidadPersonajesPorDefecto
            || personajesUnicos.Count != CantidadPersonajesPorDefecto || personajesUnicos.Contains(null))
        {
            if (!avisoArmadurasMostrado)
            {
                avisoArmadurasMostrado = true;
                Debug.LogWarning("[ZonaSalidaNivel] GameManager debe tener tres personajes distintos asignados.", this);
            }
            return;
        }

        armadurasRegistradas = manager.armaduras;
    }

    private void DetectarPersonajesInicialesEnZona()
    {
        collidersPorPersonaje.Clear();
        if (boxCollider == null || !boxCollider.enabled)
        {
            return;
        }

        Transform t = boxCollider.transform;
        Vector3 centroMundo = t.TransformPoint(boxCollider.center);
        Vector3 escalaAbsoluta = new Vector3(
            Mathf.Abs(t.lossyScale.x),
            Mathf.Abs(t.lossyScale.y),
            Mathf.Abs(t.lossyScale.z)
        );
        Vector3 mitadTamano = Vector3.Scale(boxCollider.size * 0.5f, escalaAbsoluta);

        Collider[] encontrados = Physics.OverlapBox(
            centroMundo,
            mitadTamano,
            t.rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < encontrados.Length; i++)
        {
            RegistrarColliderSiEsPersonaje(encontrados[i]);
        }
    }

    private void RegistrarColliderSiEsPersonaje(Collider other)
    {
        if (other == null || other.isTrigger)
        {
            return;
        }

        AsegurarArmaduras();
        GameObject personaje = ResolverPersonajeArmadura(other.transform);
        if (personaje == null)
        {
            return;
        }

        if (!collidersPorPersonaje.TryGetValue(personaje, out HashSet<Collider> colliders))
        {
            colliders = new HashSet<Collider>();
            collidersPorPersonaje.Add(personaje, colliders);
        }

        colliders.Add(other);
    }

    private void QuitarColliderSiEsPersonaje(Collider other)
    {
        if (other == null)
        {
            return;
        }

        GameObject personaje = ResolverPersonajeArmadura(other.transform);
        if (personaje == null)
        {
            return;
        }

        if (!collidersPorPersonaje.TryGetValue(personaje, out HashSet<Collider> colliders))
        {
            return;
        }

        colliders.Remove(other);
        if (colliders.Count == 0)
        {
            collidersPorPersonaje.Remove(personaje);
        }

    }

    private void ActualizarEstadoSalida()
    {
        LimpiarEntradasInvalidas();
        cantidadDentro = ContarPersonajesValidosDentro();
        ActualizarTextoProgresoSiCambio();

        if (muerteGlobalOcurrida)
        {
            return;
        }

        if (cantidadDentro < cantidadNecesaria)
        {
            bloqueoReintentoTrasFallo = false;
            return;
        }

        if (salidaCompletada || bloqueoReintentoTrasFallo)
        {
            return;
        }

        if (EstaBloqueadaPorInventarioOPausa())
        {
            return;
        }

        if (transicionNivel == null)
        {
            Debug.LogError($"[ZonaSalidaNivel] '{name}' no tiene asignado un TransicionNivel.", this);
            bloqueoReintentoTrasFallo = true;
            return;
        }

        if (transicionNivel.EnTransicion)
        {
            salidaCompletada = true;
            return;
        }

        bool iniciada = transicionNivel.IntentarIniciarTransicion();
        if (iniciada)
        {
            salidaCompletada = true;
        }
        else
        {
            bloqueoReintentoTrasFallo = true;
        }
    }

    private void LimpiarEntradasInvalidas()
    {
        if (collidersPorPersonaje.Count == 0)
        {
            return;
        }

        bufferPersonajesARemover.Clear();

        foreach (KeyValuePair<GameObject, HashSet<Collider>> par in collidersPorPersonaje)
        {
            GameObject personaje = par.Key;
            HashSet<Collider> colliders = par.Value;

            if (personaje == null || !personaje.activeInHierarchy || !PerteneceAArmaduras(personaje))
            {
                bufferPersonajesARemover.Add(personaje);
                continue;
            }

            bufferCollidersARemover.Clear();
            foreach (Collider col in colliders)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                {
                    bufferCollidersARemover.Add(col);
                }
            }

            for (int i = 0; i < bufferCollidersARemover.Count; i++)
            {
                colliders.Remove(bufferCollidersARemover[i]);
            }

            if (colliders.Count == 0)
            {
                bufferPersonajesARemover.Add(personaje);
            }
        }

        for (int i = 0; i < bufferPersonajesARemover.Count; i++)
        {
            collidersPorPersonaje.Remove(bufferPersonajesARemover[i]);
        }
    }

    private int ContarPersonajesValidosDentro()
    {
        if (armadurasRegistradas == null || armadurasRegistradas.Length == 0)
        {
            return 0;
        }

        int contador = 0;
        for (int i = 0; i < armadurasRegistradas.Length; i++)
        {
            GameObject personaje = armadurasRegistradas[i];
            if (personaje == null || !personaje.activeInHierarchy)
            {
                continue;
            }

            if (!collidersPorPersonaje.TryGetValue(personaje, out HashSet<Collider> colliders) || colliders.Count == 0)
            {
                continue;
            }

            if (!EstaVivo(personaje))
            {
                continue;
            }

            contador++;
        }

        return contador;
    }

    private bool EstaBloqueadaPorInventarioOPausa()
    {
        if (menuInventario != null && (menuInventario.MenuAbierto || menuInventario.TransferenciaPendiente))
        {
            return true;
        }

        if (pausaInventario != null && pausaInventario.EstaPausado)
        {
            return true;
        }

        if (Time.timeScale <= 0f)
        {
            return true;
        }

        return false;
    }

    private GameObject ResolverPersonajeArmadura(Transform objetivo)
    {
        if (objetivo == null || armadurasRegistradas == null)
        {
            return null;
        }

        for (int i = 0; i < armadurasRegistradas.Length; i++)
        {
            GameObject armadura = armadurasRegistradas[i];
            if (armadura == null)
            {
                continue;
            }

            if (objetivo == armadura.transform || objetivo.IsChildOf(armadura.transform))
            {
                return armadura;
            }
        }

        return null;
    }

    private bool PerteneceAArmaduras(GameObject candidato)
    {
        if (candidato == null || armadurasRegistradas == null)
        {
            return false;
        }

        for (int i = 0; i < armadurasRegistradas.Length; i++)
        {
            if (armadurasRegistradas[i] == candidato)
            {
                return true;
            }
        }

        return false;
    }

    private static bool EstaVivo(GameObject personaje)
    {
        SkeletonHealth salud = personaje.GetComponent<SkeletonHealth>();
        if (salud == null)
        {
            salud = personaje.GetComponentInParent<SkeletonHealth>();
        }
        if (salud == null)
        {
            salud = personaje.GetComponentInChildren<SkeletonHealth>();
        }

        return salud != null && salud.vidas > 0;
    }

    private void ActualizarTextoProgresoSiCambio()
    {
        if (textoProgreso == null)
        {
            return;
        }

        if (cantidadDentro == ultimoCantidadMostrada && cantidadNecesaria == ultimoNecesariaMostrada)
        {
            return;
        }

        ultimoCantidadMostrada = cantidadDentro;
        ultimoNecesariaMostrada = cantidadNecesaria;

        string prefijo = string.IsNullOrWhiteSpace(etiquetaProgreso) ? "Salida" : etiquetaProgreso;
        textoProgreso.text = $"{prefijo}: {cantidadDentro}/{cantidadNecesaria}";
    }
}
