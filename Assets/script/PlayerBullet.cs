using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public int damage = 1;
    public string bossTag = "Boss";
    public string playerTag = "Player"; // Добавляем тег игрока

    private void Start()
    {
        // Игнорируем коллизии с игроком на короткое время
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>(), true);

            // Включаем коллизии через 0.1 секунду
            Invoke("EnablePlayerCollision", 0.1f);
        }
    }

    private void EnablePlayerCollision()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>(), false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Debug.Log("Пуля игрока столкнулась с: " + collision.gameObject.tag);

        // Игнорируем столкновение с игроком
        if (collision.gameObject.CompareTag(playerTag))
        {
            return;
        }

        // Если пуля попадает в босса
        if (collision.gameObject.CompareTag(bossTag))
        {
            Debug.Log("Пуля игрока попала в босса");
            BossController boss = collision.gameObject.GetComponent<BossController>();
            if (boss != null)
            {
                boss.TakeDamage();
            }
            else
            {
                Debug.LogError("Компонент BossController не найден на объекте босса!");
            }

            // Уничтожаем пулю
            Destroy(gameObject);
        }
        else
        {
            // Если пуля попадает в ЛЮБОЙ другой объект (стены, землю и т.д.)
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        // Отменяем вызов метода при уничтожении объекта
        CancelInvoke("EnablePlayerCollision");
    }
}