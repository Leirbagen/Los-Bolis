using UnityEngine;

public class ArmaMelee : MonoBehaviour
{
    public int dano = 1;

    private BoxCollider hitbox;
    private bool puedeHacerDaño = false;

    private void Start()
    {
        hitbox = GetComponentInChildren<BoxCollider>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;
    }

    public void ActivarHitbox(bool estado)
    {
        puedeHacerDaño = estado;
        hitbox.enabled = estado;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!puedeHacerDaño) return;

        if (other.CompareTag("Enemigo"))
        {
            AudioManager.Instancia?.ReproducirSFX("GolpearKinsa");

            EnemigoBase enemigo = other.GetComponentInParent<EnemigoBase>();
            if (enemigo != null)
            {
                enemigo.RecibirDano(dano);
            }
        }
    }
}