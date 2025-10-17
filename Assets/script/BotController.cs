using UnityEngine;

public class BotController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 3f;
    public float groundCheckDistance = 0.8f;
    public float wallCheckDistance = 0.3f;

    [Header("Ground Settings")]
    public string groundTag = "grass";
    public string wallTag = "borders";

    [Header("Animation")]
    public Animator animator;
    public string walkAnimationName = "Walk";
    public bool flipAnimationOnTurn = true;

    [Header("Death Settings")]
    public string playerTag = "Player";
    public string bulletTag = "bullet"; // Тег пули
    public float killForceThreshold = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private bool facingRight = true;
    private bool isMoving = true;
    private float turnCooldown = 0.5f;
    private float lastTurnTime = 0f;
    private Collider2D botCollider;

    // Анимационные параметры
    private int isWalkingParam;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        botCollider = GetComponent<Collider2D>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        isWalkingParam = Animator.StringToHash(walkAnimationName);
        facingRight = true;
    }

    void Update()
    {
        CheckForObstacles();
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        if (isMoving)
        {
            Move();
        }
    }

    void Move()
    {
        float moveDirection = facingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(moveDirection * moveSpeed, rb.linearVelocity.y);
    }

    void CheckForObstacles()
    {
        // Проверяем, можно ли поворачивать (защита от слишком частых поворотов)
        if (Time.time - lastTurnTime < turnCooldown)
            return;

        Vector2 checkDirection = facingRight ? Vector2.right : Vector2.left;
        Vector2 rayStart = (Vector2)transform.position;

        // Проверяем землю впереди с небольшим смещением вниз
        Vector2 groundCheckPos = rayStart + checkDirection * groundCheckDistance + Vector2.down * 0.1f;
        RaycastHit2D groundHit = Physics2D.Raycast(
            groundCheckPos,
            Vector2.down,
            groundCheckDistance * 0.5f
        );

        // Проверяем стену впереди
        RaycastHit2D wallHit = Physics2D.Raycast(
            rayStart,
            checkDirection,
            wallCheckDistance
        );

        // Если впереди обрыв ИЛИ стена - разворачиваемся
        bool shouldTurn = (groundHit.collider == null || !groundHit.collider.CompareTag(groundTag)) ||
                         (wallHit.collider != null && (wallHit.collider.CompareTag(wallTag) || wallHit.collider.CompareTag("Bot")));

        if (shouldTurn)
        {
            TurnAround();
        }
    }

    void TurnAround()
    {
        facingRight = !facingRight;
        lastTurnTime = Time.time;

        if (flipAnimationOnTurn && spriteRenderer != null)
        {
            spriteRenderer.flipX = !spriteRenderer.flipX;
        }
    }

    void UpdateAnimations()
    {
        if (animator != null)
        {
            bool isWalking = isMoving && Mathf.Abs(rb.linearVelocity.x) > 0.1f;
            animator.SetBool(isWalkingParam, isWalking);
        }
    }

    // Обработка столкновения с игроком
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Проверяем столкновение с игроком
        if (collision.gameObject.CompareTag(playerTag))
        {
            // Проверяем, находится ли игрок сверху
            if (IsPlayerAbove(collision))
            {
                // Убиваем бота
                Die();
            }
        }

        // Проверяем столкновение с пулей
        if (collision.gameObject.CompareTag(bulletTag))
        {
            // Уничтожаем пулю
            Destroy(collision.gameObject);
            // Убиваем бота
            Die();
        }

        // Проверяем столкновение со стеной
        if (collision.gameObject.CompareTag(wallTag) && Time.time - lastTurnTime >= turnCooldown)
        {
            TurnAround();
        }
    }

    // Обработка входа в триггер (для пуль с триггер-коллайдерами)
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(bulletTag))
        {
            // Уничтожаем пулю
            Destroy(other.gameObject);
            // Убиваем бота
            Die();
        }
    }

    // Проверяем, находится ли игрок сверху бота
    bool IsPlayerAbove(Collision2D collision)
    {
        // Получаем контактные точки
        ContactPoint2D[] contacts = new ContactPoint2D[collision.contactCount];
        collision.GetContacts(contacts);

        foreach (ContactPoint2D contact in contacts)
        {
            // Если точка контакта выше центра бота, то игрок сверху
            if (contact.point.y > transform.position.y)
            {
                // Дополнительная проверка: игрок должен двигаться вниз
                Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
                if (playerRb != null && playerRb.linearVelocity.y < 0)
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Уничтожение бота
    void Die()
    {
        // Отключаем движение
        isMoving = false;

        // Отключаем коллайдер
        if (botCollider != null)
            botCollider.enabled = false;

        // Останавливаем анимацию
        if (animator != null)
            animator.SetBool(isWalkingParam, false);

        // Отключаем физику
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        // Уничтожаем объект
        Destroy(gameObject, 0.1f);
    }

    // Визуализация в редакторе
    void OnDrawGizmosSelected()
    {
        Vector2 currentPos = transform.position;
        Vector2 checkDirection = facingRight ? Vector2.right : Vector2.left;

        // Визуализация проверки земли
        Gizmos.color = Color.green;
        Vector2 groundCheckStart = currentPos + checkDirection * groundCheckDistance + Vector2.down * 0.1f;
        Vector2 groundCheckEnd = groundCheckStart + Vector2.down * (groundCheckDistance * 0.5f);
        Gizmos.DrawLine(groundCheckStart, groundCheckEnd);

        // Визуализация проверки стены
        Gizmos.color = Color.red;
        Vector2 wallCheckStart = currentPos;
        Vector2 wallCheckEnd = wallCheckStart + checkDirection * wallCheckDistance;
        Gizmos.DrawLine(wallCheckStart, wallCheckEnd);
    }
}