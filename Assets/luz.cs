using UnityEngine;

public class luz : MonoBehaviour
{
    public Light spotLight;

    public float intensidadFinal = 5000f;
    public int duracionFrames = 210;

    private int frameActual = 0;

    void Start()
    {
        if (spotLight == null)
            spotLight = GetComponent<Light>();

        frameActual = 0;
        spotLight.intensity = 0f;
    }

    void Update()
    {
        if (frameActual >= duracionFrames)
            return;

        frameActual++;

        float progreso = (float)frameActual / duracionFrames;

        spotLight.intensity = Mathf.Lerp(
            0f,
            intensidadFinal,
            progreso
        );
    }
}
