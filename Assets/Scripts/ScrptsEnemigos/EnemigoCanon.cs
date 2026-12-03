using UnityEngine;

public class EnemigoCanon : EnemigoBase
{
    [Header("Combate en Radio 360°")]
    public GameObject prefabBala;
    public Transform puntoDisparo; // Opcional
    public float radioDeteccion = 11f;
    public float alcanceBala = 12f;
    public float velocidadBala = 11f;
    public float velocidadGiro = 6f;
    public float tiempoEntreDisparos = 1.1f;

    [Header("Ciclo de Disparo y Carga")]
    public float duracionDisparo = 5f;
    public float duracionRecarga = 5f;

    private bool estaRecargando = false;
    private float temporizadorCiclo = 0f;
    private float temporizadorDisparo = 0f;

    protected override void Start()
    {
        base.Start();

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
            Transform objetivo = BuscarVikingoEnRango(radioDeteccion, false, true, 360f);

            if (objetivo != null)
            {
                Vector3 dirPlana = objetivo.position - transform.position;
                dirPlana.y = 0f;
                if (dirPlana.sqrMagnitude > 0.001f)
                {
                    Quaternion rotObjetivo = Quaternion.LookRotation(dirPlana);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, velocidadGiro * Time.deltaTime);
                }

                temporizadorDisparo -= Time.deltaTime;
                if (temporizadorDisparo <= 0f)
                {
                    DispararHacia(objetivo, prefabBala, puntoDisparo, velocidadBala, alcanceBala);
                    temporizadorDisparo = tiempoEntreDisparos;
                }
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
                Debug.Log("[Cañón] Recargando (" + duracionRecarga + "s). Acércate y presiona X.");
            else
                Debug.Log("[Cañón] Listo para disparar (" + duracionDisparo + "s).");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, distanciaParaMatar);
    }
}