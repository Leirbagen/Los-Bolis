using UnityEngine;

public class EnemigoMarciano : EnemigoBase
{
    public enum ModoMovimiento { Estatico, IdaYVuelta, PuntosDePatrulla }

    [Header("Movimiento Configurable")]
    public ModoMovimiento modoMovimiento = ModoMovimiento.IdaYVuelta;
    public float velocidadMovimiento = 2.5f;
    public float velocidadGiro = 8f;

    [Tooltip("Solo para modo IdaYVuelta")]
    public float distanciaPatrulla = 5f;

    [Tooltip("Solo para modo PuntosDePatrulla (arrastra objetos vacíos del mapa)")]
    public Transform[] puntosPatrulla;
    public float tiempoEsperaEnPunto = 0.5f;

    [Header("Combate (Corto Alcance - Solo Frente)")]
    public GameObject prefabLaser;
    public Transform puntoDisparo; // Opcional
    public float rangoVision = 6f;
    public float anguloVision = 55f;
    public float alcanceLaser = 6f;
    public float velocidadLaser = 12f;
    public float tiempoEntreDisparos = 1.2f;

    [Header("Muerte y Animación")]
    public Animator animator;
    public float tiempoAntesDeDestruir = 3f;

    private Vector3 puntoA;
    private Vector3 puntoB;
    private Vector3 destinoActual;
    private int indicePuntoActual = 0;
    private float temporizadorEspera = 0f;
    private float temporizadorDisparo = 0f;
    private bool estaMuerto = false;

    protected override void Start()
    {
        base.Start();
        puedeSerEliminado = true;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        puntoA = transform.position;
        puntoB = transform.position + transform.forward * distanciaPatrulla;

        if (modoMovimiento == ModoMovimiento.PuntosDePatrulla && puntosPatrulla != null && puntosPatrulla.Length > 0)
            destinoActual = puntosPatrulla[0].position;
        else
            destinoActual = puntoB;
    }

    protected override void Update()
    {
        base.Update();
        if (estaMuerto || Time.timeScale == 0f) return;

        if (modoMovimiento != ModoMovimiento.Estatico)
            Patrullar();

        temporizadorDisparo -= Time.deltaTime;
        Transform objetivo = BuscarVikingoEnRango(rangoVision, false, false, anguloVision);

        if (objetivo != null && temporizadorDisparo <= 0f)
        {
            DispararHacia(objetivo, prefabLaser, puntoDisparo, velocidadLaser, alcanceLaser);
            AudioManager.Instancia?.ReproducirSFX("DisparoAlien");
            temporizadorDisparo = tiempoEntreDisparos;
        }
    }

    public override void RecibirDano(int cantidad)
    {
        if (estaMuerto) return;
        base.RecibirDano(cantidad);
    }

    protected override void Morir()
    {
        if (estaMuerto) return;
        estaMuerto = true;

        Debug.Log("[Enemigo] " + gameObject.name + " fue eliminado.");

        // Desactiva colisiones para que no bloquee al jugador ni reciba más golpes
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            animator.SetTrigger("Morir");
        }

        Destroy(gameObject, tiempoAntesDeDestruir);
    }

    private void Patrullar()
    {
        if (temporizadorEspera > 0f)
        {
            temporizadorEspera -= Time.deltaTime;
            return;
        }

        Vector3 destinoPlano = new Vector3(destinoActual.x, transform.position.y, destinoActual.z);
        Vector3 dir = destinoPlano - transform.position;

        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion rotObjetivo = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, velocidadGiro * Time.deltaTime);
        }

        transform.position = Vector3.MoveTowards(transform.position, destinoPlano, velocidadMovimiento * Time.deltaTime);

        if (Vector3.Distance(transform.position, destinoPlano) <= 0.1f)
        {
            CambiarDestino();
            temporizadorEspera = tiempoEsperaEnPunto;
        }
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