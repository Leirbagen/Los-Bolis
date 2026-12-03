using UnityEngine;

public class EnemigoRobot : EnemigoBase
{
    public enum ModoMovimiento { Estatico, IdaYVuelta, PuntosDePatrulla }

    [Header("Movimiento Configurable")]
    public ModoMovimiento modoMovimiento = ModoMovimiento.IdaYVuelta;
    public float velocidadMovimiento = 2.2f;
    public float velocidadGiro = 8f;

    [Tooltip("Solo para modo IdaYVuelta")]
    public float distanciaPatrulla = 6f;

    [Tooltip("Solo para modo PuntosDePatrulla (arrastra objetos vacíos del mapa)")]
    public Transform[] puntosPatrulla;
    public float tiempoEsperaEnPunto = 0.5f;

    [Header("Combate (Frente y Espalda)")]
    public GameObject prefabLaser;
    public Transform puntoDisparo; // Opcional
    public float rangoVision = 9.5f;
    public float anguloVision = 65f;
    public float alcanceLaser = 9.5f;
    public float velocidadLaser = 13f;
    public float tiempoEntreDisparos = 0.9f;

    [Header("Ciclo de Ataque y Recarga")]
    public float duracionDisparo = 6f;
    public float duracionRecarga = 6f;

    [Header("Animación, Audio y Muerte")]
    public Animator animator;
    public AudioSource audioCaminar;
    public float tiempoAntesDeDestruir = 3f;

    private Vector3 puntoA;
    private Vector3 puntoB;
    private Vector3 destinoActual;
    private int indicePuntoActual = 0;
    private float temporizadorEspera = 0f;

    private bool estaRecargando = false;
    private bool estaMuerto = false;
    private float temporizadorCiclo = 0f;
    private float temporizadorDisparo = 0f;

    protected override void Start()
    {
        base.Start();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (audioCaminar == null) audioCaminar = GetComponent<AudioSource>();

        puntoA = transform.position;
        puntoB = transform.position + transform.forward * distanciaPatrulla;

        if (modoMovimiento == ModoMovimiento.PuntosDePatrulla && puntosPatrulla != null && puntosPatrulla.Length > 0)
            destinoActual = puntosPatrulla[0].position;
        else
            destinoActual = puntoB;

        estaRecargando = false;
        puedeSerEliminado = false;
        temporizadorCiclo = duracionDisparo;
    }

    protected override void Update()
    {
        base.Update();
        if (estaMuerto || Time.timeScale == 0f) return;

        ActualizarCiclo();

        bool estaMoviendose = false;

        if (!estaRecargando)
        {
            temporizadorDisparo -= Time.deltaTime;
            Transform objetivo = BuscarVikingoEnRango(rangoVision, true, false, anguloVision);

            // Solo se detiene y apunta si el jugador está en rango Y sin paredes de por medio
            if (objetivo != null && TieneLineaDeVision(objetivo))
            {
                RotarHacia(objetivo.position);

                if (temporizadorDisparo <= 0f)
                {
                    DispararHacia(objetivo, prefabLaser, puntoDisparo, velocidadLaser, alcanceLaser);
                    AudioManager.Instancia?.ReproducirSFX("DisparoRobot");
                    if (animator != null) animator.SetTrigger("Disparar");
                    temporizadorDisparo = tiempoEntreDisparos;
                }
            }
            else if (modoMovimiento != ModoMovimiento.Estatico)
            {
                // Si te alejas o te escondes detrás de algo, vuelve a patrullar
                estaMoviendose = Patrullar();
            }
        }

        if (animator != null)
        {
            animator.SetBool("Moviendose", estaMoviendose);
        }

        if (audioCaminar != null)
        {
            if (estaMoviendose && !audioCaminar.isPlaying) audioCaminar.Play();
            else if (!estaMoviendose && audioCaminar.isPlaying) audioCaminar.Stop();
        }
    }

    private bool TieneLineaDeVision(Transform objetivo)
    {
        Vector3 origen = puntoDisparo != null ? puntoDisparo.position : transform.position + Vector3.up * 1f;
        Vector3 destino = objetivo.position + Vector3.up * 1f;
        Vector3 direccion = destino - origen;
        float distancia = direccion.magnitude;

        if (distancia > rangoVision) return false;

        RaycastHit[] hits = Physics.RaycastAll(origen, direccion.normalized, distancia, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            // Ignora al propio robot y al jugador
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.transform == objetivo || hit.transform.IsChildOf(objetivo.root)) continue;

            // Si hay cualquier pared, columna u objeto sólido en medio, pierde la visión
            return false;
        }

        return true;
    }

    public override void RecibirDano(int cantidad)
    {
        if (estaMuerto) return;

        int vidaAnterior = vidaActual;
        base.RecibirDano(cantidad);

        // Si realmente recibió daño y sigue vivo, reproduce la animación de golpe
        if (!estaMuerto && vidaActual < vidaAnterior && vidaActual > 0 && animator != null)
        {
            animator.SetTrigger("RecibirGolpe");
        }
    }

    protected override void Morir()
    {
        if (estaMuerto) return;
        estaMuerto = true;

        Debug.Log("[Enemigo] " + gameObject.name + " fue eliminado.");

        if (audioCaminar != null) audioCaminar.Stop();
        AudioManager.Instancia?.ReproducirSFX("DestruirRobot");

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            animator.SetBool("Moviendose", false);
            animator.SetTrigger("Morir");
        }

        Destroy(gameObject, tiempoAntesDeDestruir);
    }

    private void RotarHacia(Vector3 posicionObjetivo)
    {
        Vector3 dirPlana = posicionObjetivo - transform.position;
        dirPlana.y = 0f;

        if (dirPlana.sqrMagnitude > 0.001f)
        {
            Quaternion rotObjetivo = Quaternion.LookRotation(dirPlana);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, velocidadGiro * Time.deltaTime);
        }
    }

    private void ActualizarCiclo()
    {
        temporizadorCiclo -= Time.deltaTime;

        if (temporizadorCiclo <= 0f)
        {
            estaRecargando = !estaRecargando;
            puedeSerEliminado = estaRecargando;
            temporizadorCiclo = estaRecargando ? duracionRecarga : duracionDisparo;

            if (estaRecargando)
                Debug.Log("[Robot] Recargando (" + duracionRecarga + "s).");
            else
                Debug.Log("[Robot] Modo disparo activo (" + duracionDisparo + "s).");
        }
    }

    private bool Patrullar()
    {
        if (temporizadorEspera > 0f)
        {
            temporizadorEspera -= Time.deltaTime;
            return false;
        }

        Vector3 destinoPlano = new Vector3(destinoActual.x, transform.position.y, destinoActual.z);
        RotarHacia(destinoPlano);

        transform.position = Vector3.MoveTowards(transform.position, destinoPlano, velocidadMovimiento * Time.deltaTime);

        if (Vector3.Distance(transform.position, destinoPlano) <= 0.1f)
        {
            CambiarDestino();
            temporizadorEspera = tiempoEsperaEnPunto;
            return false;
        }

        return true;
    }

    private void CambiarDestino()
    {
        if (modoMovimiento == ModoMovimiento.PuntosDePatrulla && puntosPatrulla != null && puntosPatrulla.Length > 0)
        {
            indicePuntoActual = (indicePuntoActual + 1) % puntosPatrulla.Length;
            destinoActual = puntosPatrulla[indicePuntoActual].position;
        }
        else
        {
            destinoActual = (destinoActual == puntoB) ? puntoA : puntoB;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoVision);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, distanciaParaMatar);

        Gizmos.color = Color.cyan;
        if (modoMovimiento == ModoMovimiento.IdaYVuelta)
        {
            Vector3 inicio = Application.isPlaying ? puntoA : transform.position;
            Vector3 fin = Application.isPlaying ? puntoB : transform.position + transform.forward * distanciaPatrulla;
            Gizmos.DrawLine(inicio, fin);
        }
        else if (modoMovimiento == ModoMovimiento.PuntosDePatrulla && puntosPatrulla != null && puntosPatrulla.Length > 1)
        {
            for (int i = 0; i < puntosPatrulla.Length; i++)
            {
                if (puntosPatrulla[i] == null) continue;
                Transform siguiente = puntosPatrulla[(i + 1) % puntosPatrulla.Length];
                if (siguiente != null) Gizmos.DrawLine(puntosPatrulla[i].position, siguiente.position);
            }
        }
    }
}