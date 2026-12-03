using UnityEngine;

public class EnemigoBase : MonoBehaviour
{
    [Header("Salud del Enemigo")]
    public int vidaMaxima = 3;
    protected int vidaActual;

    // En el Marciano siempre es true; en el Robot solo es true cuando recarga
    protected bool puedeSerEliminado = true;

    // Se mantiene para evitar errores en OnDrawGizmosSelected de los hijos
    [HideInInspector] public float distanciaParaMatar = 2.8f;

    protected virtual void Start()
    {
        vidaActual = vidaMaxima;
    }

    protected virtual void Update()
    {
        // Ya no usa la tecla X
    }

    public virtual void RecibirDano(int cantidad)
    {
        if (!puedeSerEliminado)
        {
            Debug.Log("[!] " + gameObject.name + " es invulnerable ahora (espera a que recargue).");
            return;
        }

        vidaActual -= cantidad;
        Debug.Log("[Enemigo] " + gameObject.name + " recibió " + cantidad + " de daño. Vida restante: " + vidaActual);

        if (vidaActual <= 0)
        {
            Morir();
        }
    }

    protected virtual void Morir()
    {
        Debug.Log("[Enemigo] " + gameObject.name + " fue eliminado.");
        gameObject.SetActive(false);
    }

    protected Transform ObtenerCuerpoMovil(SkeletonHealth salud)
    {
        CharacterController cc = salud.GetComponentInChildren<CharacterController>();
        return cc != null ? cc.transform : salud.transform;
    }

    protected Transform BuscarVikingoEnRango(float rango, bool detectarAtras, bool detectar360, float anguloVision)
    {
        SkeletonHealth[] vikingos = FindObjectsByType<SkeletonHealth>(FindObjectsSortMode.None);

        Transform mejorObjetivo = null;
        float menorDistancia = rango;

        for (int i = 0; i < vikingos.Length; i++)
        {
            SkeletonHealth salud = vikingos[i];
            if (salud == null || !salud.gameObject.activeInHierarchy || salud.vidas <= 0) continue;

            Transform cuerpo = ObtenerCuerpoMovil(salud);
            float distancia = Vector3.Distance(transform.position, cuerpo.position);
            if (distancia > menorDistancia) continue;

            if (detectar360)
            {
                menorDistancia = distancia;
                mejorObjetivo = cuerpo;
                continue;
            }

            Vector3 dirPlana = cuerpo.position - transform.position;
            dirPlana.y = 0f;
            if (dirPlana.sqrMagnitude < 0.001f) continue;

            float anguloFrente = Vector3.Angle(transform.forward, dirPlana);
            bool vistoDeFrente = anguloFrente <= anguloVision * 0.5f;

            bool vistoDeEspalda = false;
            if (detectarAtras)
            {
                float anguloAtras = Vector3.Angle(-transform.forward, dirPlana);
                vistoDeEspalda = anguloAtras <= anguloVision * 0.5f;
            }

            if (vistoDeFrente || vistoDeEspalda)
            {
                menorDistancia = distancia;
                mejorObjetivo = cuerpo;
            }
        }

        return mejorObjetivo;
    }

    protected void DispararHacia(Transform objetivo, GameObject prefabProyectil, Transform puntoDisparo, float velocidad, float alcance)
    {
        if (prefabProyectil == null || objetivo == null) return;

        Vector3 destino = objetivo.position + Vector3.up * 1f;
        Vector3 origenBase = puntoDisparo != null ? puntoDisparo.position : transform.position + Vector3.up * 1f;
        Vector3 direccion = (destino - origenBase).normalized;

        Vector3 posicionSpawn = puntoDisparo != null ? puntoDisparo.position : origenBase + direccion * 0.8f;

        GameObject instancia = Instantiate(prefabProyectil, posicionSpawn, Quaternion.LookRotation(direccion));
        ProyectilEnemigo proyectil = instancia.GetComponent<ProyectilEnemigo>();
        if (proyectil != null)
        {
            proyectil.Inicializar(velocidad, alcance, gameObject);
        }
    }

    protected void ActualizarColorVisual(bool enRecarga) { }
}