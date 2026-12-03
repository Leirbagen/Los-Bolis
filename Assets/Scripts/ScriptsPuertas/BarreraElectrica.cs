using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BarreraElectrica : MonoBehaviour
{
    private bool estaActiva = true;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    public void DesactivarBarrera()
    {
        if (!estaActiva) return;

        estaActiva = false;
        Debug.Log("[Barrera] ¡Barrera eléctrica desactivada!");
        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!estaActiva) return;

        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null)
        {
            salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        }

        if (salud != null && salud.vidas > 0)
        {
            int vidasActuales = salud.vidas;
            Debug.Log("[Barrera] " + salud.gameObject.name + " tocó la valla eléctrica. Quitando " + vidasActuales + " vidas.");
            salud.RecibirDano(vidasActuales);
        }
    }
}