using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class FinCinematica : MonoBehaviour
{
    [Header("Configuración")]
    public PlayableDirector director;
    public string nombreSiguienteEscena = "Nivel2";

    private void Awake()
    {
        if (director == null)
        {
            director = GetComponent<PlayableDirector>();
        }
    }

    private void OnEnable()
    {
        if (director != null)
        {
            director.stopped += AlTerminarCinematica;
        }
    }

    private void OnDisable()
    {
        if (director != null)
        {
            director.stopped -= AlTerminarCinematica;
        }
    }

    private void AlTerminarCinematica(PlayableDirector d)
    {
        if (!string.IsNullOrEmpty(nombreSiguienteEscena))
        {
            SceneManager.LoadScene(nombreSiguienteEscena);
        }
    }
}