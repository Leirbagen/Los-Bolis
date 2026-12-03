using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Llave : MonoBehaviour
{
    public ColorLlave colorLlave = ColorLlave.Roja;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null)
        {
            salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        }

        if (salud != null && salud.vidas > 0)
        {
            InventarioLlaves.Instancia.AgregarLlave(colorLlave);
            gameObject.SetActive(false);
        }
    }
}