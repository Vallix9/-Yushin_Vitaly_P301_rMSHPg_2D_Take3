using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BossController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 3f;
    public float changeDirectionInterval = 2f;
    public float wallCheckDistance = 1f;
    public string wallTag = "borders";

    [Header("Shooting Settings")]
    public GameObject bossBulletPrefab;
    public Transform firePoint;
    public float bulletSpeed = 8f;
    public int shotsPerBurst = 3;
    public float timeBetweenShots = 0.5f;
    public float timeBetweenBursts = 7f;
    public string playerTag = "Player";

    [Header("Animation Settings")]
    public Animator animator;
    public string flyAnimation = "Fly";
    public string attackAnimation = "Attack";
    public string takeDamageAnimation = "TakeDamage";
    public string deathAnimation = "Death";

    [Header("Health Settings")]
    public int maxHits = 15; // Босс умирает после 15 попаданий
    public string bulletTag = "Bullet";

    [Header("Win Settings")]
    public GameObject winMenu;
    public Image fadeImage;
    public float fadeDuration = 1f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private Vector2 movementDirection;
    private float directionChangeTimer;
    private float shootTimer;
    private int currentHits; // Счетчик попаданий
    private bool isTakingDamage = false;
    private bool isDead = false;

    // Анимационные параметры
    private int flyAnimationParam;
    private int attackAnimationParam;
    private int takeDamageAnimationParam;
    private int deathAnimationParam;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Находим игрока по тегу
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null)
        {
            player = playerObject.transform;
            Debug.Log("Игрок найден для босса");
        }
        else
        {
            Debug.LogError("Игрок не найден! Убедитесь, что у игрока тег: " + playerTag);
        }

        // Инициализируем анимационные параметры
        if (animator != null)
        {
            flyAnimationParam = Animator.StringToHash(flyAnimation);
            attackAnimationParam = Animator.StringToHash(attackAnimation);
            takeDamageAnimationParam = Animator.StringToHash(takeDamageAnimation);
            deathAnimationParam = Animator.StringToHash(deathAnimation);
        }

        // Устанавливаем начальное направление движения
        ChangeDirection();
        directionChangeTimer = changeDirectionInterval;
        shootTimer = timeBetweenBursts;

        // Устанавливаем начальное количество попаданий
        currentHits = 0;

        // Скрываем меню победы при старте
        if (winMenu != null)
        {
            winMenu.SetActive(false);
        }

        // Настраиваем затемнение
        if (fadeImage != null)
        {
            SetupFadeImage();
        }

        Debug.Log("Босс инициализирован. Максимум попаданий: " + maxHits);
    }

    void SetupFadeImage()
    {
        // Растягиваем изображение на весь экран
        RectTransform rectTransform = fadeImage.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchorMin = new Vector2(0, 0);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        // Устанавливаем начальную прозрачность
        Color color = fadeImage.color;
        color.a = 0f;
        fadeImage.color = color;
        fadeImage.gameObject.SetActive(false);
    }

    void Update()
    {
        if (isTakingDamage || isDead || IsPlayerDead()) return;

        UpdateTimers();
        CheckForWalls();
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        if (isTakingDamage || isDead || IsPlayerDead()) return;

        Move();
    }

    void UpdateTimers()
    {
        // Таймер смены направления
        directionChangeTimer -= Time.deltaTime;
        if (directionChangeTimer <= 0)
        {
            ChangeDirection();
            directionChangeTimer = changeDirectionInterval;
        }

        // Таймер стрельбы
        shootTimer -= Time.deltaTime;
        if (shootTimer <= 0)
        {
            StartCoroutine(ShootBurst());
            shootTimer = timeBetweenBursts;
        }
    }

    void Move()
    {
        if (rb != null)
        {
            rb.linearVelocity = movementDirection * moveSpeed;
        }
    }

    void ChangeDirection()
    {
        // Выбираем случайное направление
        float randomX = Random.Range(-1f, 1f);
        float randomY = Random.Range(-1f, 1f);
        movementDirection = new Vector2(randomX, randomY).normalized;

        // Отзеркаливаем спрайт в зависимости от направления по X
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = movementDirection.x < 0;
        }
    }

    void CheckForWalls()
    {
        // Проверяем стены во всех направлениях
        RaycastHit2D hitRight = Physics2D.Raycast(transform.position, Vector2.right, wallCheckDistance);
        RaycastHit2D hitLeft = Physics2D.Raycast(transform.position, Vector2.left, wallCheckDistance);
        RaycastHit2D hitUp = Physics2D.Raycast(transform.position, Vector2.up, wallCheckDistance);
        RaycastHit2D hitDown = Physics2D.Raycast(transform.position, Vector2.down, wallCheckDistance);

        // Если впереди стена, меняем направление
        if ((hitRight.collider != null && hitRight.collider.CompareTag(wallTag) && movementDirection.x > 0) ||
            (hitLeft.collider != null && hitLeft.collider.CompareTag(wallTag) && movementDirection.x < 0) ||
            (hitUp.collider != null && hitUp.collider.CompareTag(wallTag) && movementDirection.y > 0) ||
            (hitDown.collider != null && hitDown.collider.CompareTag(wallTag) && movementDirection.y < 0))
        {
            ChangeDirection();
            directionChangeTimer = changeDirectionInterval;
        }
    }

    IEnumerator ShootBurst()
    {
        for (int i = 0; i < shotsPerBurst; i++)
        {
            if (player != null && !isTakingDamage && !isDead && !IsPlayerDead())
            {
                ShootAtPlayer();
                yield return new WaitForSeconds(timeBetweenShots);
            }
        }
    }

    void ShootAtPlayer()
    {
        if (bossBulletPrefab == null || firePoint == null || player == null) return;

        // Запускаем анимацию атаки
        if (animator != null)
        {
            animator.SetTrigger(attackAnimationParam);
        }

        // Создаем пулю
        GameObject bullet = Instantiate(bossBulletPrefab, firePoint.position, Quaternion.identity);

        // Добавляем компонент BossBullet к пуле, если его нет
        BossBullet bossBullet = bullet.GetComponent<BossBullet>();
        if (bossBullet == null)
        {
            bossBullet = bullet.AddComponent<BossBullet>();
        }
        bossBullet.damage = 1;
        bossBullet.playerTag = "Player";

        // Направляем пулю в сторону игрока
        Vector2 directionToPlayer = (player.position - transform.position).normalized;

        // Получаем компонент Rigidbody2D пули
        Rigidbody2D rbBullet = bullet.GetComponent<Rigidbody2D>();
        if (rbBullet != null)
        {
            rbBullet.linearVelocity = directionToPlayer * bulletSpeed;
        }

        // Поворачиваем пулю в направлении движения
        float angle = Mathf.Atan2(directionToPlayer.y, directionToPlayer.x) * Mathf.Rad2Deg;
        bullet.transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

        // Автоматически уничтожаем пулю через 5 секунд
        Destroy(bullet, 5f);
    }

    void UpdateAnimations()
    {
        if (animator == null) return;

        // Всегда проигрываем анимацию полета, когда босс не получает урон
        animator.SetBool(flyAnimationParam, !isTakingDamage && !isDead);
    }

    // Обработка получения урона (теперь считаем попадания)
    public void TakeDamage()
    {
        if (isTakingDamage || isDead)
        {
            Debug.Log("Босс не может получить урон: isTakingDamage=" + isTakingDamage + ", isDead=" + isDead);
            return;
        }

        currentHits++;
        StartCoroutine(DamageEffect());

        Debug.Log($"Босс получил попадание: {currentHits}/{maxHits}");

        if (currentHits >= maxHits)
        {
            Debug.Log("Босс умирает!");
            Die();
        }
    }

    IEnumerator DamageEffect()
    {
        isTakingDamage = true;

        // Запускаем анимацию получения урона
        if (animator != null)
        {
            animator.SetTrigger(takeDamageAnimationParam);
        }

        // Мигание спрайтом (опционально)
        if (spriteRenderer != null)
        {
            Color originalColor = spriteRenderer.color;
            spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.2f);
            spriteRenderer.color = originalColor;
        }

        // Останавливаем движение на короткое время
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        yield return new WaitForSeconds(0.5f);

        isTakingDamage = false;

        // Меняем направление после получения урона
        ChangeDirection();
    }

    void Die()
    {
        isDead = true;

        // Останавливаем все корутины
        StopAllCoroutines();

        // Отключаем движение и коллайдеры
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
        {
            collider.enabled = false;
        }

        // Запускаем анимацию смерти
        if (animator != null)
        {
            animator.SetTrigger(deathAnimationParam);
        }

        // Запускаем корутину победы
        StartCoroutine(WinRoutine());

        Debug.Log("Босс побежден!");
    }

    IEnumerator WinRoutine()
    {
        // Ждем завершения анимации смерти (если есть)
        yield return new WaitForSeconds(1f);

        // Плавное затемнение
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            float timer = 0f;

            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                float alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                Color color = fadeImage.color;
                color.a = alpha;
                fadeImage.color = color;
                yield return null;
            }
        }

        // Показываем меню победы
        if (winMenu != null)
        {
            winMenu.SetActive(true);
        }

        // Отключаем управление игроком
        PlayerController playerController = FindObjectOfType<PlayerController>();
        if (playerController != null)
        {
            playerController.enabled = false;
        }
    }


    // Обработка столкновений со стенами
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag(wallTag))
        {
            ChangeDirection();
        }
    }

    bool IsPlayerDead()
    {
        PlayerController playerController = FindObjectOfType<PlayerController>();
        bool playerDead = playerController != null && playerController.IsDead();
        if (playerDead)
        {
            Debug.Log("Игрок мертв, босс останавливается");
        }
        return playerDead;
    }

    // Визуализация в редакторе
    void OnDrawGizmosSelected()
    {
        // Визуализация проверки стен
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, Vector2.right * wallCheckDistance);
        Gizmos.DrawRay(transform.position, Vector2.left * wallCheckDistance);
        Gizmos.DrawRay(transform.position, Vector2.up * wallCheckDistance);
        Gizmos.DrawRay(transform.position, Vector2.down * wallCheckDistance);

        // Визуализация направления движения
        if (Application.isPlaying)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, movementDirection * 2f);
        }
    }
}