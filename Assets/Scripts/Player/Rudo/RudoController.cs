using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(ThirdPersonController))]
public class RudoController : MonoBehaviour
{
    [Header("1. Armas Visuales (Dentro de Rudo_Rigify)")]
    [Tooltip("Arrastra aquí 'Pico | modelo original' desde la jerarquía de Rudo_Rigify")]
    public GameObject objetoPicoEnMano;
    [Tooltip("Arrastra aquí todas las piezas de la Honda desde Rudo_Rigify")]
    public GameObject[] partesHonda;

    [Header("2. Lógica de Armas (Hitbox y Punto de Disparo)")]
    [Tooltip("Objeto con el script ArmaMelee (la hitbox del pico en la mano)")]
    public ArmaMelee scriptArma;
    [Tooltip("Objeto con el script ArmaDistancia (punto desde donde sale la piedra)")]
    public ArmaDistancia scriptHonda;

    [Header("3. Cámara y UI de Apuntado")]
    public GameObject camaraApuntado;
    public GameObject miraUI;

    [Header("4. Animación de Aburrido")]
    public float tiempoParaAburrirse = 15.0f;
    private float timerQuieto = 0f;

    private int armaActual = 1;
    private bool estaAtacando = false;

    private ThirdPersonController controladorBase;
    public Animator animator;
    public StarterAssetsInputs inputs;
    private Transform camaraPrincipal;

    private void Start()
    {
        controladorBase = GetComponent<ThirdPersonController>();
        inputs = GetComponent<StarterAssetsInputs>();
        animator = GetComponent<Animator>();
        if (Camera.main != null) camaraPrincipal = Camera.main.transform;

        controladorBase.canJump = false;

        if (camaraApuntado != null) camaraApuntado.SetActive(false);
        if (miraUI != null) miraUI.SetActive(false);

        CambiarArma(1);
    }

    private void OnDisable()
    {
        if (camaraApuntado != null) camaraApuntado.SetActive(false);
        if (miraUI != null) miraUI.SetActive(false);
        if (controladorBase != null) controladorBase.isStrafing = false;

        timerQuieto = 0f;
        if (animator != null)
        {
            animator.SetBool("Apuntando", false);
            animator.SetBool("Aburrido", false);
        }
    }

    private void Update()
    {
        if (estaAtacando) return;

        bool estaApuntando = Mouse.current != null && Mouse.current.rightButton.isPressed;

        if (!estaApuntando && Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) CambiarArma(1);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) CambiarArma(2);
        }

        if (armaActual == 1)
        {
            if (animator != null) animator.SetBool("Apuntando", false);

            if (inputs.attack && controladorBase.Grounded)
            {
                inputs.attack = false;
                EjecutarAtaque();
                return;
            }
        }
        else if (armaActual == 2 && scriptHonda != null)
        {
            if (estaApuntando && controladorBase.Grounded)
            {
                controladorBase.canMove = true;
                controladorBase.isStrafing = true;
                inputs.move.y = 0f;
                inputs.sprint = false;

                if (camaraApuntado != null && !camaraApuntado.activeSelf) camaraApuntado.SetActive(true);
                if (miraUI != null && !miraUI.activeSelf) miraUI.SetActive(true);
                if (animator != null) animator.SetBool("Apuntando", true);

                RotarConCamara();

                if (inputs.attack)
                {
                    inputs.attack = false;
                    // Solo dispara la animación si la honda no está en cooldown
                    if (scriptHonda.Disparar() && animator != null)
                    {
                        animator.SetTrigger("Disparar");
                    }
                }
            }
            else
            {
                controladorBase.isStrafing = false;

                if (camaraApuntado != null && camaraApuntado.activeSelf) camaraApuntado.SetActive(false);
                if (miraUI != null && miraUI.activeSelf) miraUI.SetActive(false);
                if (animator != null) animator.SetBool("Apuntando", false);

                controladorBase.canMove = true;
                inputs.attack = false;
            }
        }

        ActualizarAnimacionAburrido(armaActual == 2 && estaApuntando);
    }

    private void ActualizarAnimacionAburrido(bool apuntandoActualmente)
    {
        bool estaQuieto = !estaAtacando
                          && !apuntandoActualmente
                          && controladorBase.Grounded
                          && inputs.move == Vector2.zero;

        if (estaQuieto)
        {
            timerQuieto += Time.deltaTime;
            if (timerQuieto >= tiempoParaAburrirse && animator != null)
            {
                animator.SetBool("Aburrido", true);
            }
        }
        else
        {
            timerQuieto = 0f;
            if (animator != null) animator.SetBool("Aburrido", false);
        }
    }

    private void CambiarArma(int nuevaArma)
    {
        armaActual = nuevaArma;
        bool usarPico = (armaActual == 1);
        bool usarHonda = (armaActual == 2);

        // Encendemos o apagamos las mallas visuales dentro de Rudo_Rigify
        if (objetoPicoEnMano != null) objetoPicoEnMano.SetActive(usarPico);

        if (partesHonda != null)
        {
            foreach (GameObject parte in partesHonda)
            {
                if (parte != null) parte.SetActive(usarHonda);
            }
        }

        // Encendemos o apagamos los scripts de hitbox y disparo
        if (scriptArma != null) scriptArma.gameObject.SetActive(usarPico);
        if (scriptHonda != null) scriptHonda.gameObject.SetActive(usarHonda);

        if (camaraApuntado != null) camaraApuntado.SetActive(false);
        if (miraUI != null) miraUI.SetActive(false);

        if (animator != null)
        {
            animator.SetBool("Apuntando", false);
            animator.SetBool("Aburrido", false);
        }

        timerQuieto = 0f;
        controladorBase.canMove = true;
        controladorBase.isStrafing = false;
    }

    private void RotarConCamara()
    {
        if (camaraPrincipal == null && Camera.main != null) camaraPrincipal = Camera.main.transform;
        if (camaraPrincipal == null) return;

        Vector3 direccionVista = camaraPrincipal.forward;
        direccionVista.y = 0f;

        if (direccionVista.sqrMagnitude > 0.01f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionVista);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * 15f);
        }
    }

    private void EjecutarAtaque()
    {
        estaAtacando = true;
        timerQuieto = 0f;
        controladorBase.canMove = false;

        if (animator != null)
        {
            animator.SetBool("Aburrido", false);
            animator.SetTrigger("Ataque");
        }
    }

    public void ActivarDaño()
    {
        if (scriptArma != null) scriptArma.ActivarHitbox(true);
    }

    public void DesactivarDaño()
    {
        if (scriptArma != null) scriptArma.ActivarHitbox(false);
    }

    public void TerminarAtaque()
    {
        controladorBase.canMove = true;
        estaAtacando = false;
    }
}