using UnityEngine;

public class EnemigoRobot : EnemigoBase
{
    [Header("Patrulla en Pasillo")]
    public float distanciaPatrulla = 6f;
    public float velocidadMovimiento = 2.2f;

    [Header("Combate (Frente y Espalda)")]
    public GameObject prefabLaser;
    public float rangoVision = 9.5f;
    public float anguloVision = 65f;
    public float alcanceLaser = 9.5f;
    public float velocidadLaser = 13f;
    public float tiempoEntreDisparos = 0.9f;

    [Header("Ciclo de Ataque y Recarga")]
    public float duracionDisparo = 6f;
    public float duracionRecarga = 6f;

    private Vector3 puntoA;
    private Vector3 puntoB;
    private Vector3 destinoActual;

    private bool estaRecargando = false;
    private float temporizadorCiclo = 0f;
    private float temporizadorDisparo = 0f;

    protected override void Start()
    {
        base.Start();

        puntoA = transform.position;
        puntoB = transform.position + transform.forward * distanciaPatrulla;
        destinoActual = puntoB;

        estaRecargando = false;
        puedeSerEliminado = false;
        temporizadorCiclo = duracionDisparo;
        ActualizarColorVisual(false);
    }

    protected override void Update()
    {
        base.Update();
        if (Time.timeScale == 0f) return;

        ActualizarCiclo();

        if (!estaRecargando)
        {
            Patrullar();

            temporizadorDisparo -= Time.deltaTime;
            Transform objetivo = BuscarVikingoEnRango(rangoVision, true, false, anguloVision);

            if (objetivo != null && temporizadorDisparo <= 0f)
            {
                DispararHacia(objetivo, prefabLaser, null, velocidadLaser, alcanceLaser);
                temporizadorDisparo = tiempoEntreDisparos;
            }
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
            ActualizarColorVisual(estaRecargando);

            if (estaRecargando)
                Debug.Log("[Robot] Recargando (" + duracionRecarga + "s). Acércate y presiona X.");
            else
                Debug.Log("[Robot] Modo disparo activo (" + duracionDisparo + "s).");
        }
    }

    private void Patrullar()
    {
        transform.position = Vector3.MoveTowards(transform.position, destinoActual, velocidadMovimiento * Time.deltaTime);

        if (Vector3.Distance(transform.position, destinoActual) <= 0.05f)
        {
            destinoActual = (destinoActual == puntoB) ? puntoA : puntoB;

            Vector3 dir = destinoActual - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoVision);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, distanciaParaMatar);
    }
}