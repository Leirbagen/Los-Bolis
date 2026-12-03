
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AlienAbductionEffect : MonoBehaviour
{
    [Header("INICIO DE LA ANIMACION")]
    public int startFrame = 236;
    public float framesPerSecond = 30f;

    [Header("PARTICULAS")]
    public float emissionRate = 100f;
    public float minSize = 0.015f;
    public float maxSize = 0.045f;

    [Header("MOVIMIENTO ASCENDENTE")]
    public float upwardSpeedMin = 1.4f;
    public float upwardSpeedMax = 2.5f;

    [Header("ESPIRAL")]
    public float spiralMin = 0.7f;
    public float spiralMax = 1.8f;

    private ParticleSystem ps;
    private float startTime;
    private bool effectStarted = false;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        startTime = Time.time;

        ConfigureParticles();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var emission = ps.emission;
        emission.enabled = false;
    }

    void ConfigureParticles()
    {
        var main = ps.main;

        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        main.startSpeed = 0.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new Color(0.75f, 0.9f, 1f, 0.9f);
        main.gravityModifier = 0f;
        main.maxParticles = 15000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // EMISION
        var emission = ps.emission;
        emission.rateOverTime = emissionRate;

        // MOVIMIENTO ASCENDENTE Y ESPIRAL
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;

        // Todos los ejes usan Two Constants
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);

        velocity.y = new ParticleSystem.MinMaxCurve(
            upwardSpeedMin,
            upwardSpeedMax
        );

        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        // VELOCIDAD ORBITAL
        // Todos los ejes usan Two Constants
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);

        velocity.orbitalY = new ParticleSystem.MinMaxCurve(
            spiralMin,
            spiralMax
        );

        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);

        // NOISE: MOVIMIENTO ORGANICO
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.15f;
        noise.damping = true;
        noise.octaveCount = 2;
        noise.quality = ParticleSystemNoiseQuality.High;

        // COLOR BLANCO AZULADO
        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(
                    new Color(0.35f, 0.65f, 1f), 0f),

                new GradientColorKey(
                    new Color(0.85f, 0.95f, 1f), 0.5f),

                new GradientColorKey(
                    Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f, 0.2f),
                new GradientAlphaKey(0.8f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        // TAMANO DE PARTICULAS
        var size = ps.sizeOverLifetime;
        size.enabled = true;

        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.2f),
            new Keyframe(0.35f, 1f),
            new Keyframe(1f, 0f)
        );

        size.size = new ParticleSystem.MinMaxCurve(
            1f, sizeCurve
        );

        // ESTELAS LUMINOSAS
        var trails = ps.trails;
        trails.enabled = true;
        trails.mode = ParticleSystemTrailMode.PerParticle;
        trails.ratio = 0.3f;
        trails.lifetime = new ParticleSystem.MinMaxCurve(0.7f);
        trails.minVertexDistance = 0.025f;
        trails.dieWithParticles = true;

        AnimationCurve trailWidth = new AnimationCurve(
            new Keyframe(0f, 0.3f),
            new Keyframe(0.3f, 1f),
            new Keyframe(1f, 0f)
        );

        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(
            1f, trailWidth
        );

        // RENDERIZADO
        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    void Update()
    {
        if (effectStarted)
            return;

        // CALCULO DEL FRAME ACTUAL
        int currentFrame = Mathf.FloorToInt(
            (Time.time - startTime) * framesPerSecond
        );

        // INICIAR EN EL FRAME 236
        if (currentFrame >= startFrame)
        {
            effectStarted = true;

            var emission = ps.emission;
            emission.enabled = true;

            ps.Play();
        }
    }
}
