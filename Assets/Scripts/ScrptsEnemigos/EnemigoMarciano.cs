using UnityEngine;

public class EnemigoMarciano : EnemigoBase
{
    [Header("Patrulla en Pasillo")]
    public float distanciaPatrulla = 5f;
    public float velocidadMovimiento = 2.5f;

    [Header("Combate (Corto Alcance - Solo Frente)")]
    public GameObject prefabLaser;
    public Transform puntoDisparo; // Opcional
    public float rangoVision = 6f;
    public float anguloVision = 55f;
    public float alcanceLaser = 6f;
    public float velocidadLaser = 12f;
    public float tiempoEntreDisparos = 1.2f;

    private Vector3 puntoA;
    private Vector3 puntoB;
    private Vector3 destinoActual;
    private float temporizadorDisparo = 0f;

    protected override void Start()
    {
        base.Start();
        puedeSerEliminado = true;

        puntoA = transform.position;
        puntoB = transform.position + transform.forward * distanciaPatrulla;
        destinoActual = puntoB;
    }

    protected override void Update()
    {
        base.Update();
        if (Time.timeScale == 0f) return;

        Patrullar();

        temporizadorDisparo -= Time.deltaTime;
        Transform objetivo = BuscarVikingoEnRango(rangoVision, false, false, anguloVision);

        if (objetivo != null && temporizadorDisparo <= 0f)
        {
            DispararHacia(objetivo, prefabLaser, puntoDisparo, velocidadLaser, alcanceLaser);
            temporizadorDisparo = tiempoEntreDisparos;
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