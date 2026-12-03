using UnityEngine;

public class EnemigoBase : MonoBehaviour
{
    [Header("Eliminación Cuerpo a Cuerpo (Tecla X)")]
    public float distanciaParaMatar = 2.8f;

    [Header("Feedback Visual (Cubos/Cilindros)")]
    public Renderer renderVisual;
    public Color colorAtaque = Color.red;
    public Color colorRecarga = Color.yellow;

    protected bool puedeSerEliminado = true;

    protected virtual void Start()
    {
        if (renderVisual == null)
        {
            renderVisual = GetComponentInChildren<Renderer>();
        }

        ActualizarColorVisual(false);
    }

    protected virtual void Update()
    {
        if (Time.timeScale == 0f) return;

        RevisarEliminacionConX();
    }

    private void RevisarEliminacionConX()
    {
        if (!Input.GetKeyDown(KeyCode.X)) return;

        Transform vikingoActivo = ObtenerVikingoControlado();
        if (vikingoActivo == null) return;

        float distancia = Vector3.Distance(transform.position, vikingoActivo.position);
        if (distancia <= distanciaParaMatar)
        {
            if (puedeSerEliminado)
            {
                Debug.Log("[X] Eliminaste a " + gameObject.name + " de un solo golpe.");
                gameObject.SetActive(false);
            }
            else
            {
                Debug.Log("[!] " + gameObject.name + " está en modo ataque. Espera a que recargue (amarillo) para matarlo con X.");
            }
        }
    }

    // Obtiene el transform que realmente se mueve (PlayerArmature con CharacterController)
    protected Transform ObtenerCuerpoMovil(SkeletonHealth salud)
    {
        CharacterController cc = salud.GetComponentInChildren<CharacterController>();
        return cc != null ? cc.transform : salud.transform;
    }

    // Encuentra qué vikingo estás controlando actualmente sin depender de GameManager
    protected Transform ObtenerVikingoControlado()
    {
        SkeletonHealth[] vikingos = FindObjectsByType<SkeletonHealth>(FindObjectsSortMode.None);

        for (int i = 0; i < vikingos.Length; i++)
        {
            SkeletonHealth salud = vikingos[i];
            if (salud == null || !salud.gameObject.activeInHierarchy || salud.vidas <= 0) continue;

            Transform cuerpo = ObtenerCuerpoMovil(salud);
            MonoBehaviour tpc = cuerpo.GetComponent("ThirdPersonController") as MonoBehaviour;
            if (tpc != null)
            {
                if (tpc.enabled) return cuerpo;
                continue;
            }

            // Respaldo si el controlador tuviera otro nombre
            MonoBehaviour input = cuerpo.GetComponent("PlayerInput") as MonoBehaviour;
            if (input != null && input.enabled) return cuerpo;
        }

        return null;
    }

    // Busca al vikingo vivo más cercano dentro del rango y ángulo indicados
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

        // Apunta al torso (+1 en Y) porque el pivote del personaje está en los pies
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

    protected void ActualizarColorVisual(bool enRecarga)
    {
        if (renderVisual != null)
        {
            renderVisual.material.color = enRecarga ? colorRecarga : colorAtaque;
        }
    }
}