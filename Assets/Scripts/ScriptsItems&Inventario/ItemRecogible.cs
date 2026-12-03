using UnityEngine;

public class ItemRecogible : MonoBehaviour
{
    [SerializeField] private ItemDatos itemDatos;

    [Header("Sonido de recogida")]
    [SerializeField] private AudioClip sonidoAlRecoger;
    [SerializeField, Range(0f, 1f)] private float volumenSonido = 1f;

    private bool recogido;
    private bool procesandoRecogida;
    private InventarioPersonaje duenoAlSoltar;
    private float distanciaParaRecoger;

    public ItemDatos ItemDatos => itemDatos;

    public void ConfigurarComoSoltado(ItemDatos datos, InventarioPersonaje dueno)
    {
        itemDatos = datos;
        duenoAlSoltar = dueno;
        distanciaParaRecoger = Vector3.Distance(transform.position, dueno.transform.position) + 0.5f;
    }

    private void Update()
    {
        // Debe alejarse antes de poder recoger de nuevo su propio objeto.
        if (duenoAlSoltar != null
            && Vector3.Distance(transform.position, duenoAlSoltar.transform.position) > distanciaParaRecoger)
        {
            duenoAlSoltar = null;
        }
    }

    private void Awake()
    {
        if (itemDatos == null)
        {
            Debug.LogWarning($"[ItemRecogible] '{name}' no tiene asignado un ItemDatos.", this);
        }

        if (!TieneColliderTriggerEnRaiz())
        {
            Debug.LogWarning($"[ItemRecogible] '{name}' requiere un Collider 3D en la raíz marcado como Is Trigger.", this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        IntentarRecogerDesdeCollider(other);
    }

    private void OnTriggerStay(Collider other)
    {
        IntentarRecogerDesdeCollider(other);
    }

    private void IntentarRecogerDesdeCollider(Collider other)
    {
        if (recogido || procesandoRecogida || !isActiveAndEnabled || itemDatos == null || other == null)
        {
            return;
        }

        InventarioPersonaje inventario = other.GetComponentInParent<InventarioPersonaje>();
        if (inventario == null || !inventario.gameObject.activeInHierarchy)
        {
            return;
        }

        if (!EstaVivo(inventario))
        {
            return;
        }

        if (inventario == duenoAlSoltar) return;

        procesandoRecogida = true;
        bool agregado;
        try
        {
            agregado = inventario.IntentarAgregar(itemDatos);
        }
        finally
        {
            procesandoRecogida = false;
        }

        if (!agregado)
        {
            return;
        }

        recogido = true;
        DesactivarColliders();
        ReproducirSonidoRecogida();
        Destroy(gameObject);
    }

    private void ReproducirSonidoRecogida()
    {
        if (sonidoAlRecoger == null || volumenSonido <= 0f) return;

        AudioManager audio = AudioManager.Instancia;
        if (audio != null && audio.fuenteSFX != null && audio.fuenteSFX.isActiveAndEnabled)
        {
            audio.ReproducirSFX(sonidoAlRecoger, volumenSonido);
            return;
        }

        // El sonido sigue reproduciendose aunque el item se destruya.
        Camera camara = Camera.main;
        AudioSource.PlayClipAtPoint(sonidoAlRecoger,
            camara != null ? camara.transform.position : transform.position, volumenSonido);
    }

    private static bool EstaVivo(InventarioPersonaje inventario)
    {
        SkeletonHealth salud = inventario.GetComponent<SkeletonHealth>();
        if (salud == null)
        {
            salud = inventario.GetComponentInParent<SkeletonHealth>();
        }
        if (salud == null)
        {
            salud = inventario.GetComponentInChildren<SkeletonHealth>();
        }

        return salud != null && salud.vidas > 0;
    }

    private bool TieneColliderTriggerEnRaiz()
    {
        Collider[] colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].isTrigger)
            {
                return true;
            }
        }

        return false;
    }

    private void DesactivarColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }
    }
}
