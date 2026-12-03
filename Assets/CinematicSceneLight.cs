
using UnityEngine;

public class CinematicSceneLight : MonoBehaviour
{
    [Header("REFERENCIA DE LUZ")]
    public Light sceneLight;

    [Header("INICIO")]
    public int startFrame = 236;
    public float framesPerSecond = 30f;

    [Tooltip("Activa la luz desde cero en el frame inicial")]
    public bool fadeInFromZero = false;

    [Header("APARICION CINEMATOGRAFICA")]
    public int fadeInFrames = 45;

    [Header("PULSACION DE LUZ")]
    [Range(0f, 0.5f)]
    public float pulseAmount = 0.10f;

    public float pulseSpeed = 0.65f;

    [Header("FLUCTUACION ORGANICA")]
    [Range(0f, 0.2f)]
    public float flickerAmount = 0.035f;

    public float flickerSpeed = 2f;

    [Header("SOMBRAS")]
    public bool enableSoftShadows = true;

    [Range(0f, 1f)]
    public float shadowStrength = 0.8f;

    private float originalIntensity;
    private float startTime;

    void Awake()
    {
        if (sceneLight == null)
            sceneLight = GetComponent<Light>();

        if (sceneLight == null)
        {
            Debug.LogError("No se encontro una luz asignada.");
            enabled = false;
            return;
        }

        // Guardar la intensidad original
        originalIntensity = sceneLight.intensity;

        // Mantener el color original configurado en Unity
        // No modificamos sceneLight.color.

        startTime = Time.time;

        // Sombras cinematograficas
        if (enableSoftShadows)
        {
            sceneLight.shadows = LightShadows.Soft;
            sceneLight.shadowStrength = shadowStrength;
        }

        if (fadeInFromZero)
            sceneLight.intensity = 0f;
    }

    void Update()
    {
        float elapsedTime = Time.time - startTime;

        // Calcular frame actual
        int currentFrame = Mathf.FloorToInt(
            elapsedTime * framesPerSecond
        );

        // Esperar hasta el frame de inicio
        if (currentFrame < startFrame)
        {
            if (fadeInFromZero)
                sceneLight.intensity = 0f;

            return;
        }

        // Tiempo transcurrido desde el inicio del efecto
        float effectTime =
            (currentFrame - startFrame) / framesPerSecond;

        // Entrada progresiva
        float fade = 1f;

        if (fadeInFromZero && fadeInFrames > 0)
        {
            fade = Mathf.Clamp01(
                (currentFrame - startFrame) /
                (float)fadeInFrames
            );

            // Suavizar la entrada
            fade = Mathf.SmoothStep(0f, 1f, fade);
        }

        // Pulsacion suave de la iluminacion
        float pulse = Mathf.Sin(
            effectTime * pulseSpeed * Mathf.PI * 2f
        );

        float pulseMultiplier = 1f + pulse * pulseAmount;

        // Fluctuacion organica mediante ruido
        float noise = Mathf.PerlinNoise(
            effectTime * flickerSpeed,
            0.37f
        );

        float flickerMultiplier =
            1f + (noise - 0.5f) * 2f * flickerAmount;

        // Intensidad cinematografica final
        sceneLight.intensity =
            originalIntensity *
            fade *
            pulseMultiplier *
            flickerMultiplier;
    }
}
