using System.Collections.Generic;
using UnityEngine;

public class BombaColocada : MonoBehaviour
{
    [Header("Configuración de explosión")]
    [SerializeField, Min(0f)] private float tiempoMecha = 2.5f;
    [SerializeField, Min(0.01f)] private float radioExplosion = 2.5f;
    [SerializeField, Min(0)] private int dano = 1;
    [SerializeField] private bool afectaJugadores = true;
    [SerializeField] private LayerMask capasAfectadas = ~0;

    [Header("Efecto visual opcional")]
    [SerializeField] private GameObject prefabEfectoVisual;

    [Header("Rango y explosión visual")]
    [SerializeField] private bool mostrarRango = true;
    [SerializeField] private Material materialEfectos;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoAlColocar;
    [SerializeField] private AudioClip sonidoMecha;
    [SerializeField] private AudioClip sonidoExplosion;
    [SerializeField, Range(0f, 1f)] private float volumenSonido = 1f;

    private bool armada;
    private bool explotada;
    private float tiempoRestante;
    private AudioSource fuenteMecha;
    private LineRenderer indicadorRango;
    private Material materialRango;

    public bool Armada => armada;
    public bool Explotada => explotada;
    public float TiempoRestante => tiempoRestante;

    private void OnValidate()
    {
        if (tiempoMecha < 0f)
        {
            tiempoMecha = 0f;
        }

        if (radioExplosion < 0.01f)
        {
            radioExplosion = 0.01f;
        }

        if (dano < 0)
        {
            dano = 0;
        }
    }

    public void Armar(GameObject dueno)
    {
        if (armada || explotada)
        {
            return;
        }

        IgnorarColisionesConDueno(dueno);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        tiempoRestante = tiempoMecha;
        armada = true;
        ReproducirSonido(sonidoAlColocar);
        IniciarSonidoMecha();
        CrearIndicadorRango();
    }

    private void Update()
    {
        if (!armada || explotada)
        {
            return;
        }

        tiempoRestante -= Time.deltaTime;
        ActualizarIndicadorRango();
        if (tiempoRestante <= 0f)
        {
            Explotar();
        }
    }

    private void Explotar()
    {
        if (explotada)
        {
            return;
        }

        explotada = true;
        armada = false;

        if (fuenteMecha != null)
        {
            fuenteMecha.Stop();
        }
        ReproducirSonido(sonidoExplosion);

        Vector3 origenExplosion = transform.position;

        if (prefabEfectoVisual != null)
        {
            Instantiate(prefabEfectoVisual, origenExplosion, Quaternion.identity);
        }
        else
        {
            CrearParticulasExplosion(origenExplosion, false);
            CrearParticulasExplosion(origenExplosion, true);
        }

        if (dano > 0)
        {
            Collider[] collidersDetectados = Physics.OverlapSphere(
                origenExplosion,
                radioExplosion,
                capasAfectadas,
                QueryTriggerInteraction.Collide
            );

            HashSet<SkeletonHealth> jugadoresAfectados = new HashSet<SkeletonHealth>();
            HashSet<EnemigoBase> enemigosAfectados = new HashSet<EnemigoBase>();
            HashSet<DestructiblePorBomba> destructiblesAfectados = new HashSet<DestructiblePorBomba>();

            for (int i = 0; i < collidersDetectados.Length; i++)
            {
                Collider col = collidersDetectados[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (afectaJugadores)
                {
                    SkeletonHealth salud = col.GetComponentInParent<SkeletonHealth>();
                    if (salud != null && salud.vidas > 0 && jugadoresAfectados.Add(salud))
                    {
                        salud.RecibirDano(dano);
                    }
                }

                EnemigoBase enemigo = col.GetComponentInParent<EnemigoBase>();
                if (enemigo != null && enemigo.isActiveAndEnabled && enemigosAfectados.Add(enemigo))
                {
                    enemigo.RecibirDano(dano);
                }

                DestructiblePorBomba destructible = col.GetComponentInParent<DestructiblePorBomba>();
                if (destructible != null && !destructible.EstaDestruido && destructiblesAfectados.Add(destructible))
                {
                    destructible.RecibirExplosion(dano);
                }
            }
        }

        Destroy(gameObject);
    }

    private void CrearIndicadorRango()
    {
        if (!mostrarRango || materialEfectos == null) return;
        GameObject circulo = new GameObject("RangoExplosion");
        circulo.transform.SetParent(transform, false);
        indicadorRango = circulo.AddComponent<LineRenderer>();
        materialRango = new Material(materialEfectos);
        materialRango.mainTexture = Texture2D.whiteTexture;
        materialRango.color = Color.white;
        indicadorRango.sharedMaterial = materialRango;
        indicadorRango.useWorldSpace = true;
        indicadorRango.loop = true;
        indicadorRango.positionCount = 64;
        indicadorRango.widthMultiplier = 0.045f;
        indicadorRango.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        indicadorRango.receiveShadows = false;
        ActualizarIndicadorRango();
    }

    private void ActualizarIndicadorRango()
    {
        if (indicadorRango == null) return;
        Vector3 centro = transform.position;
        float distanciaSuelo = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(centro + Vector3.up * 0.1f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform) || hit.normal.y < 0.5f
                || hit.collider.GetComponentInParent<SkeletonHealth>() != null
                || hit.collider.GetComponentInParent<EnemigoBase>() != null) continue;
            if (hit.distance < distanciaSuelo)
            {
                distanciaSuelo = hit.distance;
                centro.y = hit.point.y + 0.025f;
            }
        }
        // Intersección de la esfera de daño con la altura del suelo.
        float altura = transform.position.y - centro.y;
        float radioSuelo = Mathf.Sqrt(Mathf.Max(0f, radioExplosion * radioExplosion - altura * altura));
        Color color = Color.Lerp(new Color(1f, 0.65f, 0.05f), Color.red,
            tiempoMecha > 0f ? 1f - tiempoRestante / tiempoMecha : 1f);
        indicadorRango.startColor = indicadorRango.endColor = color;
        for (int i = 0; i < indicadorRango.positionCount; i++)
        {
            float angulo = i * Mathf.PI * 2f / indicadorRango.positionCount;
            indicadorRango.SetPosition(i, centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radioSuelo);
        }
    }

    private void CrearParticulasExplosion(Vector3 posicion, bool humo)
    {
        if (materialEfectos == null) return;
        GameObject efecto = new GameObject(humo ? "ExplosionBomba_Humo" : "ExplosionBomba_Fuego");
        efecto.transform.position = posicion;
        ParticleSystem particulas = efecto.AddComponent<ParticleSystem>();
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var principal = particulas.main;
        principal.loop = false;
        principal.playOnAwake = false;
        principal.duration = 0.1f;
        principal.startDelay = humo ? 0.08f : 0f;
        principal.startLifetime = humo ? 0.85f : 0.55f;
        principal.startSpeed = new ParticleSystem.MinMaxCurve(radioExplosion * (humo ? 0.25f : 0.4f), radioExplosion * (humo ? 0.6f : 1.3f));
        principal.startSize = new ParticleSystem.MinMaxCurve(radioExplosion * (humo ? 0.2f : 0.3f), radioExplosion * (humo ? 0.5f : 0.6f));
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.gravityModifier = humo ? -0.06f : 0f;
        principal.stopAction = ParticleSystemStopAction.Destroy;
        var emision = particulas.emission;
        emision.rateOverTime = 0;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(humo ? 14 : 28)) });
        var forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = radioExplosion * 0.08f;
        var color = particulas.colorOverLifetime;
        color.enabled = true;
        Gradient gradiente = new Gradient();
        gradiente.SetKeys(new[] {
            new GradientColorKey(humo ? new Color(0.35f, 0.32f, 0.29f) : new Color(1f, 0.9f, 0.35f), 0f),
            new GradientColorKey(humo ? new Color(0.18f, 0.18f, 0.18f) : new Color(1f, 0.25f, 0.02f), 0.65f),
            new GradientColorKey(new Color(0.15f, 0.1f, 0.07f), 1f)
        }, new[] { new GradientAlphaKey(humo ? 0.6f : 0.95f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradiente;
        var tamano = particulas.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.3f));
        ParticleSystemRenderer renderer = particulas.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materialEfectos;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particulas.Play();
    }

    private void OnDestroy()
    {
        if (materialRango != null) Destroy(materialRango);
    }

    private void IniciarSonidoMecha()
    {
        if (sonidoMecha == null || volumenSonido <= 0f) return;

        fuenteMecha = gameObject.AddComponent<AudioSource>();
        fuenteMecha.playOnAwake = false;
        fuenteMecha.clip = sonidoMecha;
        fuenteMecha.loop = true;
        fuenteMecha.spatialBlend = 0f;
        fuenteMecha.volume = volumenSonido;
        fuenteMecha.Play();
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (clip == null || volumenSonido <= 0f) return;

        AudioManager audio = AudioManager.Instancia;
        if (audio != null && audio.fuenteSFX != null && audio.fuenteSFX.isActiveAndEnabled)
        {
            audio.ReproducirSFX(clip, volumenSonido);
            return;
        }

        // El sonido puede terminar aunque la bomba se destruya.
        Camera camara = Camera.main;
        AudioSource.PlayClipAtPoint(clip,
            camara != null ? camara.transform.position : transform.position, volumenSonido);
    }

    private void IgnorarColisionesConDueno(GameObject dueno)
    {
        if (dueno == null)
        {
            return;
        }

        Collider[] collidersBomba = GetComponentsInChildren<Collider>(true);
        Collider[] collidersDueno = dueno.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < collidersBomba.Length; i++)
        {
            Collider colBomba = collidersBomba[i];
            if (colBomba == null || !colBomba.enabled || !colBomba.gameObject.activeInHierarchy)
            {
                continue;
            }

            for (int j = 0; j < collidersDueno.Length; j++)
            {
                Collider colDueno = collidersDueno[j];
                if (colDueno == null || !colDueno.enabled || !colDueno.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Physics.IgnoreCollision(colBomba, colDueno, true);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, radioExplosion);
    }
}
