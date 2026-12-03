using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PuertaBloqueada : MonoBehaviour
{
    [Header("Configuración de Llave")]
    public ColorLlave colorRequerido = ColorLlave.Roja;
    public bool consumirLlave = true;

    private bool estaAbierta = false;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (estaAbierta) return;

        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null)
        {
            salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        }

        if (salud != null && salud.vidas > 0)
        {
            if (InventarioLlaves.Instancia.TieneLlave(colorRequerido))
            {
                if (consumirLlave)
                {
                    InventarioLlaves.Instancia.UsarLlave(colorRequerido);
                }

                estaAbierta = true;
                Debug.Log("[Puerta] ¡Puerta " + colorRequerido + " desbloqueada!");
                gameObject.SetActive(false);
            }
            else
            {
                Debug.Log("[Puerta] Bloqueada. Necesitas la llave " + colorRequerido + ".");
            }
        }
    }
}