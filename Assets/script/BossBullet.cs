using UnityEngine;

public class BossBullet : MonoBehaviour
{
    public int damage = 1;
    public string playerTag = "Player";
    public string bossTag = "Boss"; // Добавляем тег босса

    private void Start()
    {
        // Игнорируем коллизии с боссом на короткое время
        GameObject boss = GameObject.FindGameObjectWithTag(bossTag);
        if (boss != null)
        {
            Physics2D.IgnoreCollision(GetComponent<Collider2D>(), boss.GetComponent<Collider2D>(), true);

            // Включаем коллизии через 0.1 секунду
            Invoke("EnableBossCollision", 0.1f);
        }
    }

    private void EnableBossCollision()
    {
        GameObject boss = GameObject.FindGameObjectWithTag(bossTag);
        if (boss != null)
        {
            Physics2D.IgnoreCollision(GetComponent<Collider2D>(), boss.GetComponent<Collider2D>(), false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Debug.Log("Пуля босса столкнулась с: " + collision.gameObject.tag);

        // Игнорируем столкновение с боссом
        if (collision.gameObject.CompareTag(bossTag))
        {
            return;
        }

        // Если пуля попадает в игрока
        if (collision.gameObject.CompareTag(playerTag))
        {
            Debug.Log("Пуля босса попала в игрока");
            PlayerController player = collision.gameObject.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage);
            }
            else
            {
                Debug.LogError("Компонент PlayerController не найден на объекте игрока!");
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
        CancelInvoke("EnableBossCollision");
    }
}