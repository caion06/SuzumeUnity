using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Referências de componentes e estados internos de movimento
    private Animator anim;
    private CharacterController controller;

    private Vector3 move;
    private float verticalVelocity;
    private bool jumpRequested;

    // Proteções contra oscilação do CharacterController
    private bool isJumping;
    private float jumpLockTimer;
    private float groundedGraceTimer;

    [Header("Configurações")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float rotationSpeed = 10f;

    // Obtém as referências dos componentes no início da execução
    private void Start()
    {
        anim = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
    }

    // Atualiza física de movimento, animações e verifica queda fora do cenário
    private void Update()
    {
        Movement();
        HandleAnimations();

        // Reposiciona o jogador caso caia abaixo do limite do mapa (respawn)
        if (transform.position.y <= -14f)
        {
            transform.position = new Vector3(-3.5f, -1.5f, 0f);
            verticalVelocity = 0f;
            isJumping = false;
        }
    }

    // Captura o input de direção e limita a magnitude para evitar velocidade extra na diagonal
    private void OnMove(InputValue inputValue)
    {
        Vector2 input = inputValue.Get<Vector2>();
        move = Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
    }

    // Captura o input de pulo e valida se o personagem pode saltar
    private void OnJump()
    {
        // Permite pular se estiver no chão ou dentro da margem de tolerância (0.1s)
        if ((controller.isGrounded || groundedGraceTimer > 0f) && !isJumping)
        {
            jumpRequested = true;
        }
    }

    // No método Movement(), garante que o 'velocity' horizontal continua a usar o 'move' atual:
    private void Movement()
    {
        // Atualiza tolerância de chão
        if (controller.isGrounded)
        {
            groundedGraceTimer = 0.1f;
        }
        else
        {
            groundedGraceTimer -= Time.deltaTime;
        }

        if (jumpLockTimer > 0f)
        {
            jumpLockTimer -= Time.deltaTime;
        }

        if (controller.isGrounded && verticalVelocity < 0f && jumpLockTimer <= 0f)
        {
            verticalVelocity = -3f;
        }

        // Inicia o pulo
        if (jumpRequested)
        {
            verticalVelocity = jumpForce;
            isJumping = true;
            jumpLockTimer = 0.2f;
            groundedGraceTimer = 0f;

            anim.CrossFadeInFixedTime("Jump", 0.1f);
            jumpRequested = false;
        }

        verticalVelocity += gravity * Time.deltaTime;

        // A velocidade horizontal usa o 'move' capturado pelas teclas
        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Rotaciona o personagem se houver movimento
        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    // No HandleAnimations(), permitimos que o parâmetro Speed continue a atualizar mesmo logo após a aterrissagem:
    private void HandleAnimations()
    {
        // Se estiver a saltar ativamente pela animação de pulo, evitamos sobrescrever de imediato,
        // mas assim que o tempo de trava acabar e ele estiver no chão, atualizamos a Blend Tree com base no input (move.magnitude)
        if (controller.isGrounded && jumpLockTimer <= 0f)
        {
            if (isJumping)
            {
                isJumping = false; // Reseta a flag de salto ao aterrar com segurança
            }

            // Calcula a velocidade com base em se estás a pressionar as teclas de movimento
            float targetSpeed = move.magnitude;

            // Atualiza a Blend Tree suavemente. Se continuas a segurar as teclas, 'targetSpeed' será 1 (Run)
            anim.SetFloat("Speed", targetSpeed, 0.15f, Time.deltaTime);
        }
    }
}