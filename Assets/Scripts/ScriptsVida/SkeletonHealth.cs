using UnityEngine;
using System;

public class SkeletonHealth : MonoBehaviour
{
    [Header("Configuración de Salud")]
    public int maxVidas = 3;
    public int vidas;

    public static event Action OnCualquierVidaCambiada;

    private float proximoDanoPermitido = 0f;
    private Animator animator;

    private void OnEnable()
    {
        GameManager.OnMuerteGlobal += Morir;
    }

    private void OnDisable()
    {
        GameManager.OnMuerteGlobal -= Morir;
    }

    private void Awake()
    {
        vidas = maxVidas;
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        OnCualquierVidaCambiada?.Invoke();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Time.time < proximoDanoPermitido) return;

        EnemyDano peligro = hit.gameObject.GetComponentInParent<EnemyDano>();

        if (peligro != null)
        {
            RecibirDano(peligro.dano);
            proximoDanoPermitido = Time.time + peligro.tiempoEntreDanos;
        }
    }

    public void RecibirDano(int cantidad)
    {
        if (vidas <= 0) return;

        vidas = Mathf.Clamp(vidas - cantidad, 0, maxVidas);
        Debug.Log("[-] " + gameObject.name + " recibió daño. Vidas: " + vidas);
        AudioManager.Instancia?.ReproducirSFX("RecibirDano");
        OnCualquierVidaCambiada?.Invoke();

        if (vidas <= 0)
        {
            GameManager.Instancia.DispararMuerteGlobal();
        }
        else if (animator != null)
        {
            // Dispara la animación propia de cada personaje
            animator.SetTrigger("RecibirDano");
        }
    }

    public void Curar(int cantidad)
    {
        if (vidas >= maxVidas) return;

        vidas = Mathf.Clamp(vidas + cantidad, 0, maxVidas);
        OnCualquierVidaCambiada?.Invoke();
    }

    private void Morir()
    {
        gameObject.SetActive(false);
    }
}