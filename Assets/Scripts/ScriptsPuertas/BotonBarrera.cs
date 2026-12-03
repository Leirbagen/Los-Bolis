using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BotonBarrera : MonoBehaviour
{
    [Header("Conexión")]
    [Tooltip("Arrastra aquí el objeto de la barrera eléctrica que apagará este botón")]
    public BarreraElectrica barreraObjetivo;

    [Header("Modo de Activación")]
    [Tooltip("Desmarcado = se activa al pisarlo. Marcado = requiere presionar la tecla E")]
    public bool requiereTeclaE = false;

    [Header("Feedback Visual")]
    public Renderer renderBoton;
    public Color colorActivado = Color.green;

    private bool yaActivado = false;
    private bool vikingoEnZona = false;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        if (renderBoton == null) renderBoton = GetComponentInChildren<Renderer>();
    }

    private void Update()
    {
        if (yaActivado || !requiereTeclaE || !vikingoEnZona) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            ActivarBoton();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (yaActivado) return;

        SkeletonHealth salud = BuscarSalud(other);
        if (salud != null && salud.vidas > 0)
        {
            vikingoEnZona = true;

            if (!requiereTeclaE)
                ActivarBoton();
            else
                Debug.Log("[Botón] Presiona [E] para desactivar la barrera.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (BuscarSalud(other) != null)
        {
            vikingoEnZona = false;
        }
    }

    private void ActivarBoton()
    {
        yaActivado = true;

        if (renderBoton != null)
            renderBoton.material.color = colorActivado;

        if (barreraObjetivo != null)
            barreraObjetivo.DesactivarBarrera();
    }

    private SkeletonHealth BuscarSalud(Collider other)
    {
        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null) salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        return salud;
    }
}