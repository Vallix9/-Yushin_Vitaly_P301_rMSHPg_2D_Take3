using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class CameraTriggerPair
{
    public Collider2D trigger;
    public Transform cameraTarget;
}

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float jumpForce = 12f;

    [Header("Ground Check")]
    public float checkRadius = 0.2f;
    public string groundTag = "Ground";

    [Header("Health Settings")]
    public int maxHits = 3; // Игрок умирает после 3 попаданий

    [Header("Camera Settings")]
    public Camera playerCamera;
    public Transform defaultCameraTarget;

    [Header("Camera Triggers")]
    public CameraTriggerPair[] cameraTriggers;

    [Header("Death Settings")]
    public GameObject deathMenu;
    public Image fadeImage;
    public float fadeDuration = 1f;

    [Header("Animation Settings")]
    public string idleAnimation = "PL";
    public string runAnimation = "PLRight";
    public string jumpAnimation = "PLJump";

    [Header("Shooting Settings")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float bulletSpeed = 10f;
    public float fireRate = 0.5f;
    public string bulletTag = "Bullet";

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Transform groundCheck;

    private float moveInput;
    private bool isGrounded;
    private bool isJumping;
    private bool isDead = false;
    private string currentAnimation;
    private float nextFireTime = 0f;
    private bool facingRight = true;
    private int currentHits; // Текущее количество попаданий

    // Для отслеживания состояний триггеров
    private Dictionary<Collider2D, bool> triggerStates = new Dictionary<Collider2D, bool>();
    private Transform currentCameraTarget;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null)
            {
                playerCamera = FindObjectOfType<Camera>();
            }
        }

        if (deathMenu != null)
        {
            deathMenu.SetActive(false);
        }

        if (fadeImage != null)
        {
            SetupFadeImage();
        }

        CreateGroundCheck();
        InitializeCameraSystem();

        // Устанавливаем начальную анимацию
        currentAnimation = idleAnimation;
        if (animator != null)
        {
            animator.Play(currentAnimation);
        }

        // Изначально игрок смотрит вправо
        facingRight = true;

        // Сбрасываем количество попаданий
        currentHits = 0;

        Debug.Log("Игрок инициализирован. Максимум попаданий: " + maxHits);
    }

    void SetupFadeImage()
    {
        RectTransform rectTransform = fadeImage.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchorMin = new Vector2(0, 0);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        Color color = fadeImage.color;
        color.a = 0f;
        fadeImage.color = color;
        fadeImage.gameObject.SetActive(false);
    }

    void Update()
    {
        if (isDead) return;

        CheckGrounded();
        moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            isJumping = true;
        }

        // Обработка стрельбы
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }

        UpdateAnimations();
        UpdateCameraPosition();
    }

    void FixedUpdate()
    {
        if (isDead) return;

        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        if (isJumping)
        {
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            isJumping = false;
        }
    }

    // Метод стрельбы
    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogWarning("BulletPrefab или FirePoint не назначены!");
            return;
        }

        // Создаем пулю
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);

        // Добавляем компонент PlayerBullet к пуле
        PlayerBullet playerBullet = bullet.GetComponent<PlayerBullet>();
        if (playerBullet == null)
        {
            playerBullet = bullet.AddComponent<PlayerBullet>();
        }
        playerBullet.damage = 1;
        playerBullet.bossTag = "Boss"; // Убедитесь, что у босса есть этот тег

        // Назначаем тег пуле
        bullet.tag = bulletTag;

        // Получаем компонент Rigidbody2D пули
        Rigidbody2D rbBullet = bullet.GetComponent<Rigidbody2D>();
        if (rbBullet != null)
        {
            // Определяем направление выстрела (в сторону, куда смотрит игрок)
            float direction = facingRight ? 1f : -1f;
            rbBullet.linearVelocity = new Vector2(direction * bulletSpeed, 0f);

            // Если нужно, можно также развернуть спрайт пули
            SpriteRenderer bulletSprite = bullet.GetComponent<SpriteRenderer>();
            if (bulletSprite != null && !facingRight)
            {
                bulletSprite.flipX = true;
            }
        }

        // Автоматически уничтожаем пулю через 3 секунды (на всякий случай)
        Destroy(bullet, 3f);

        Debug.Log("Выстрел! Направление: " + (facingRight ? "вправо" : "влево"));
    }

    // Метод для получения урона (теперь считаем попадания)
    public void TakeDamage(int damage)
    {
        if (isDead)
        {
            Debug.Log("Игрок уже мертв, не может получить урон");
            return;
        }

        currentHits++;
        StartCoroutine(DamageEffect());

        Debug.Log($"Игрок получил попадание: {currentHits}/{maxHits}");

        if (currentHits >= maxHits)
        {
            Debug.Log("Игрок умирает!");
            StartCoroutine(DieWithFade());
        }
    }

    IEnumerator DamageEffect()
    {
        // Мигание спрайтом при получении урона
        if (spriteRenderer != null)
        {
            Color originalColor = spriteRenderer.color;
            spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.2f);
            spriteRenderer.color = originalColor;
        }
    }

    void InitializeCameraSystem()
    {
        if (defaultCameraTarget != null)
        {
            currentCameraTarget = defaultCameraTarget;
        }
        else
        {
            Debug.LogError("Default Camera Target не назначен в инспекторе!");
        }

        if (cameraTriggers != null)
        {
            foreach (var triggerPair in cameraTriggers)
            {
                if (triggerPair != null && triggerPair.trigger != null)
                {
                    triggerStates[triggerPair.trigger] = false;
                }
            }
        }
    }

    void CreateGroundCheck()
    {
        foreach (Transform child in transform)
        {
            if (child.name == "GroundCheck")
            {
                groundCheck = child;
                return;
            }
        }

        GameObject groundCheckObj = new GameObject("GroundCheck");
        groundCheckObj.transform.SetParent(transform);
        groundCheckObj.transform.localPosition = new Vector3(0, -0.5f, 0);
        groundCheck = groundCheckObj.transform;
    }

    void CheckGrounded()
    {
        if (groundCheck == null)
        {
            CreateGroundCheck();
            return;
        }

        Collider2D[] colliders = Physics2D.OverlapCircleAll(groundCheck.position, checkRadius);

        isGrounded = false;

        foreach (Collider2D collider in colliders)
        {
            if (collider != null && collider.gameObject != gameObject && collider.CompareTag(groundTag))
            {
                isGrounded = true;
                break;
            }
        }
    }

    void UpdateAnimations()
    {
        if (animator == null) return;

        // Определяем какая анимация должна проигрываться
        string newAnimation;

        if (!isGrounded)
        {
            // В прыжке всегда проигрываем анимацию прыжка
            newAnimation = jumpAnimation;
        }
        else if (Mathf.Abs(moveInput) > 0.01f)
        {
            // Движение влево/вправо
            newAnimation = runAnimation;
        }
        else
        {
            // Стоим на месте
            newAnimation = idleAnimation;
        }

        // Меняем анимацию только если она изменилась
        if (newAnimation != currentAnimation)
        {
            animator.Play(newAnimation);
            currentAnimation = newAnimation;
        }

        // Обновляем направление взгляда игрока
        if (spriteRenderer != null)
        {
            if (moveInput > 0)
            {
                spriteRenderer.flipX = false;
                facingRight = true;
            }
            else if (moveInput < 0)
            {
                spriteRenderer.flipX = true;
                facingRight = false;
            }
        }
    }

    void UpdateCameraPosition()
    {
        if (currentCameraTarget != null && playerCamera != null)
        {
            Vector3 targetPosition = new Vector3(
                currentCameraTarget.position.x,
                currentCameraTarget.position.y,
                playerCamera.transform.position.z
            );
            playerCamera.transform.position = targetPosition;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("Игрок столкнулся с: " + other.tag);

        if (other.CompareTag("kill") || other.CompareTag("maus"))
        {
            Debug.Log("Игрок попал в kill зону или коснулся maus");
            StartCoroutine(DieWithFade());
            return;
        }

        // Добавляем проверку на пулю босса
        if (other.CompareTag("BossBullet"))
        {
            Debug.Log("Игрок попал пулей босса");
            TakeDamage(1); // Каждое попадание = 1 урону
            Destroy(other.gameObject); // Уничтожаем пулю
            return;
        }

        if (cameraTriggers == null) return;

        for (int i = 0; i < cameraTriggers.Length; i++)
        {
            var triggerPair = cameraTriggers[i];

            if (triggerPair == null) continue;
            if (triggerPair.trigger == null) continue;

            if (triggerPair.trigger == other)
            {
                if (triggerStates.ContainsKey(triggerPair.trigger))
                {
                    triggerStates[triggerPair.trigger] = !triggerStates[triggerPair.trigger];
                }
                else
                {
                    triggerStates[triggerPair.trigger] = true;
                }

                if (triggerStates[triggerPair.trigger])
                {
                    if (triggerPair.cameraTarget != null)
                    {
                        currentCameraTarget = triggerPair.cameraTarget;
                        UpdateCameraPosition();
                    }
                }
                else
                {
                    if (defaultCameraTarget != null)
                    {
                        currentCameraTarget = defaultCameraTarget;
                        UpdateCameraPosition();
                    }
                }
                break;
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("kill") || collision.gameObject.CompareTag("maus"))
        {
            Debug.Log("Игрок столкнулся с kill или maus объектом");
            StartCoroutine(DieWithFade());
        }
    }

    IEnumerator DieWithFade()
    {
        if (isDead) yield break;

        isDead = true;
        rb.linearVelocity = Vector2.zero;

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

        if (deathMenu != null)
        {
            deathMenu.SetActive(true);
        }

        Debug.Log("Игрок умер!");
    }

    public void RestartScene()
    {
        StartCoroutine(RestartSceneCoroutine());
    }

    IEnumerator RestartSceneCoroutine()
    {
        if (deathMenu != null)
        {
            deathMenu.SetActive(false);
        }

        if (fadeImage != null)
        {
            float timer = 0f;
            Color color = fadeImage.color;
            float startAlpha = color.a;

            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                float alpha = Mathf.Lerp(startAlpha, 0f, timer / fadeDuration);
                color.a = alpha;
                fadeImage.color = color;
                yield return null;
            }

            fadeImage.gameObject.SetActive(false);
        }

        yield return new WaitForSeconds(0.1f);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Метод для проверки, жив ли игрок (для BossController)
    public bool IsDead()
    {
        return isDead;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            CreateGroundCheck();
        }

        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }

        if (cameraTriggers != null && cameraTriggers.Length > 0)
        {
            Gizmos.color = Color.blue;
            foreach (var triggerPair in cameraTriggers)
            {
                if (triggerPair == null || triggerPair.trigger == null || triggerPair.cameraTarget == null)
                    continue;

                Gizmos.DrawLine(triggerPair.trigger.bounds.center, triggerPair.cameraTarget.position);
                Gizmos.DrawWireSphere(triggerPair.cameraTarget.position, 0.5f);
            }
        }
    }
}