using UnityEngine;

public class IntercambioInventario : MonoBehaviour
{
    [SerializeField, Min(0f)] private float distanciaMaximaIntercambio = 3f;

    private bool transferenciaActiva;
    private int indicePersonajeOrigen = -1;
    private int indiceRanuraOrigen = -1;
    private GameObject personajeOrigen;
    private InventarioPersonaje inventarioOrigen;
    private SkeletonHealth saludOrigen;
    private ItemDatos itemPendiente;

    public float DistanciaMaximaIntercambio => distanciaMaximaIntercambio;
    public bool TransferenciaActiva => transferenciaActiva;
    public int IndicePersonajeOrigen => indicePersonajeOrigen;
    public int IndiceRanuraOrigen => indiceRanuraOrigen;
    public ItemDatos ItemPendiente => itemPendiente;

    private void OnValidate()
    {
        if (distanciaMaximaIntercambio < 0f)
        {
            distanciaMaximaIntercambio = 0f;
        }
    }

    private void OnDisable()
    {
        CancelarTransferencia();
    }

    private void OnDestroy()
    {
        CancelarTransferencia();
    }

    public bool IntentarIniciarTransferencia(
        int indicePersonaje,
        GameObject objetoOrigen,
        InventarioPersonaje inventario,
        SkeletonHealth salud,
        int indiceRanura
    )
    {
        if (transferenciaActiva)
        {
            return false;
        }

        if (objetoOrigen == null || !objetoOrigen.activeInHierarchy)
        {
            return false;
        }

        if (inventario == null || !inventario.isActiveAndEnabled)
        {
            return false;
        }

        if (!EstaVivo(salud))
        {
            return false;
        }

        if (indiceRanura < 0 || indiceRanura >= InventarioPersonaje.Capacidad)
        {
            return false;
        }

        ItemDatos item = inventario.ObtenerItem(indiceRanura);
        if (item == null)
        {
            return false;
        }

        transferenciaActiva = true;
        indicePersonajeOrigen = indicePersonaje;
        indiceRanuraOrigen = indiceRanura;
        personajeOrigen = objetoOrigen;
        inventarioOrigen = inventario;
        saludOrigen = salud;
        itemPendiente = item;
        return true;
    }

    public bool IntentarConfirmarTransferencia(
        int indicePersonajeDestino,
        GameObject objetoDestino,
        InventarioPersonaje inventarioDestino,
        SkeletonHealth saludDestino,
        int indiceRanuraDestino
    )
    {
        if (!transferenciaActiva)
        {
            return false;
        }

        if (!EsOrigenAunValido())
        {
            CancelarTransferencia();
            return false;
        }

        if (indicePersonajeDestino == indicePersonajeOrigen)
        {
            return false;
        }

        if (objetoDestino == null || objetoDestino == personajeOrigen || !objetoDestino.activeInHierarchy)
        {
            return false;
        }

        if (inventarioDestino == null || inventarioDestino == inventarioOrigen || !inventarioDestino.isActiveAndEnabled)
        {
            return false;
        }

        if (!EstaVivo(saludDestino))
        {
            return false;
        }

        if (indiceRanuraDestino < 0 || indiceRanuraDestino >= InventarioPersonaje.Capacidad)
        {
            return false;
        }

        float distancia = Vector3.Distance(personajeOrigen.transform.position, objetoDestino.transform.position);
        if (distancia > distanciaMaximaIntercambio)
        {
            return false;
        }

        if (inventarioDestino.ObtenerItem(indiceRanuraDestino) != null)
        {
            return false;
        }

        bool transferido = inventarioOrigen.IntentarTransferir(
            indiceRanuraOrigen,
            inventarioDestino,
            indiceRanuraDestino
        );

        if (!transferido)
        {
            return false;
        }

        CancelarTransferencia();
        return true;
    }

    public bool IntentarSoltarItem()
    {
        if (!EsOrigenAunValido())
        {
            CancelarTransferencia();
            return false;
        }
        if (itemPendiente.PrefabRecogible == null)
        {
            Debug.LogWarning("[IntercambioInventario] Asigna el Prefab Recogible en " + itemPendiente.name, this);
            return false;
        }

        // Busca suelo cercano sin atravesar personajes ni colocar el objeto dentro de una pared.
        Transform origen = personajeOrigen.transform;
        Vector3 pies = origen.position;
        CharacterController controlador = personajeOrigen.GetComponent<CharacterController>();
        if (controlador != null)
            pies.y = controlador.bounds.min.y;
        Vector3 frente = Vector3.ProjectOnPlane(origen.forward, Vector3.up).normalized;
        Vector3[] direcciones = { frente, -frente, origen.right, -origen.right, Vector3.zero };
        Physics.SyncTransforms();
        foreach (Vector3 direccion in direcciones)
        {
            Vector3 candidato = pies + direccion * 0.8f;
            if (Physics.Linecast(pies + Vector3.up * 0.3f, candidato + Vector3.up * 0.3f,
                out RaycastHit obstaculo, ~0, QueryTriggerInteraction.Ignore)
                && obstaculo.collider.GetComponentInParent<SkeletonHealth>() == null) continue;

            RaycastHit[] suelos = Physics.RaycastAll(candidato + Vector3.up * 0.5f, Vector3.down,
                2f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(suelos, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit suelo in suelos)
            {
                if (suelo.normal.y < 0.5f || suelo.collider.GetComponentInParent<SkeletonHealth>() != null) continue;
                bool bloqueado = false;
                foreach (Collider col in Physics.OverlapSphere(suelo.point + Vector3.up * 0.2f, 0.15f, ~0, QueryTriggerInteraction.Ignore))
                    if (col.GetComponentInParent<SkeletonHealth>() == null) { bloqueado = true; break; }
                if (bloqueado) continue;
                ItemRecogible objeto = Instantiate(itemPendiente.PrefabRecogible, suelo.point, Quaternion.identity);
                Renderer[] modelos = objeto.GetComponentsInChildren<Renderer>();
                float baseModelo = float.PositiveInfinity;
                foreach (Renderer modelo in modelos)
                    if (modelo.enabled && modelo.gameObject.activeInHierarchy)
                        baseModelo = Mathf.Min(baseModelo, modelo.bounds.min.y);
                if (!float.IsPositiveInfinity(baseModelo))
                    objeto.transform.position += Vector3.up * (suelo.point.y - baseModelo + 0.03f);
                objeto.ConfigurarComoSoltado(itemPendiente, inventarioOrigen);
                if (!inventarioOrigen.IntentarQuitar(indiceRanuraOrigen))
                {
                    objeto.gameObject.SetActive(false);
                    Destroy(objeto.gameObject);
                    return false;
                }
                CancelarTransferencia();
                return true;
            }
        }
        return false;
    }

    public void CancelarTransferencia()
    {
        transferenciaActiva = false;
        indicePersonajeOrigen = -1;
        indiceRanuraOrigen = -1;
        personajeOrigen = null;
        inventarioOrigen = null;
        saludOrigen = null;
        itemPendiente = null;
    }

    public bool EsOrigenAunValido()
    {
        if (!transferenciaActiva)
        {
            return false;
        }

        if (personajeOrigen == null || !personajeOrigen.activeInHierarchy)
        {
            return false;
        }

        if (inventarioOrigen == null || !inventarioOrigen.isActiveAndEnabled)
        {
            return false;
        }

        if (!EstaVivo(saludOrigen))
        {
            return false;
        }

        if (itemPendiente == null)
        {
            return false;
        }

        return inventarioOrigen.ObtenerItem(indiceRanuraOrigen) == itemPendiente;
    }

    private static bool EstaVivo(SkeletonHealth salud)
    {
        return salud != null && salud.vidas > 0;
    }
}
