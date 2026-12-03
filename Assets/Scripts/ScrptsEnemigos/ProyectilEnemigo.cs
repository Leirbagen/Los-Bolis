using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProyectilEnemigo : MonoBehaviour
{
    public int dano = 1;

    private float velocidad = 10f;
    private float alcanceMaximo = 6f;
    private float distanciaRecorrida = 0f;
    private GameObject dueno;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    public void Inicializar(float nuevaVelocidad, float nuevoAlcance, GameObject quienDisparo)
    {
        velocidad = nuevaVelocidad;
        alcanceMaximo = nuevoAlcance;
        dueno = quienDisparo;
        distanciaRecorrida = 0f;
    }

    private void Update()
    {
        float paso = velocidad * Time.deltaTime;
        transform.position += transform.forward * paso;
        distanciaRecorrida += paso;

        if (distanciaRecorrida >= alcanceMaximo)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignora al enemigo que lo disparó y a otros proyectiles
        if (dueno != null && (other.gameObject == dueno || other.transform.IsChildOf(dueno.transform))) return;
        if (other.GetComponent<ProyectilEnemigo>() != null) return;

        // Busca el script de vida en el personaje sin tocar sus prefabs
        SkeletonHealth salud = other.GetComponentInParent<SkeletonHealth>();
        if (salud == null)
        {
            salud = other.transform.root.GetComponentInChildren<SkeletonHealth>();
        }

        if (salud != null)
        {
            salud.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        // Si choca con una pared o suelo sólido, se destruye
        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}