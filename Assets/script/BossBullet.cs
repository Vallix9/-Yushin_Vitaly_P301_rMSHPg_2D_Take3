using UnityEngine;

public class BossBullet : MonoBehaviour
{
    public int damage = 10;
    public string playerTag = "Player";

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Если пуля попадает в игрока
        if (other.CompareTag(playerTag))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage);
            }

            // Уничтожаем пулю
            Destroy(gameObject);
        }

        // Если пуля попадает в стену
        if (other.CompareTag("borders"))
        {
            Destroy(gameObject);
        }
    }
}