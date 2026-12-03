using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody))]
public class PuertaAutomatica : MonoBehaviour
{
    [Header("Objeto que se desliza")]
    [Tooltip("Arrastra aquí el cubo o modelo 3D hijo de la puerta")]
    public Transform puertaVisual;

    [Header("Movimiento Corredizo")]
    [Tooltip("Ej: (3, 0, 0) desliza a la derecha, (0, 3, 0) hacia arriba")]
    public Vector3 desplazamientoApertura = new Vector3(3f, 0f, 0f);
    public float velocidad = 4f;

    private Vector3 posicionCerrada;
    private Vector3 posicionAbierta;
    private HashSet<SkeletonHealth> vikingosCerca = new HashSet<SkeletonHealth>();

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
        if (puertaVisual != null)
        {
            posicionCerrada = puertaVisual.localPosition;
            posicionAbierta = posicionCerrada + desplazamientoApertura;
        }
    }

    private void Update()
    {
        if (puertaVisual == null) return;

        // Limpia si algún vikingo muere dentro de la zona
        vikingosCerca.RemoveWhere(v => v == null || !v.gameObject.activeInHierarchy || v.vidas <= 0);

        Vector3 objetivo = vikingosCerca.Count > 0 ? posicionAbierta : posicionCerrada;
        puertaVisual.localPosition = Vector3.MoveTowards(
            puertaVisual.localPosition,
            objetivo,
            velocidad * Time.deltaTime
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        SkeletonHealth salud = BuscarSalud(other);
        if (salud != null) vikingosCerca.Add(salud);
    }

    private void OnTriggerExit(Collider other)
    {
        SkeletonHealth salud = BuscarSalud(other);
        if (salud != null) vikingosCerca.Remove(salud);
    }

    private SkeletonHealth BuscarSalud(Collider other)
    {
        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null) salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        return salud;
    }
}