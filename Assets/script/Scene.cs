using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class Scene : MonoBehaviour
{
    [Header("Trigger Settings")]
    public string playerTag = "Player"; // Тег игрока

    [Header("Scene Settings")]
    public int sceneToLoad = 1; // Индекс сцены для загрузки
    public float transitionDelay = 1f; // Задержка перед переходом

    void Start()
    {
        // Если тег не назначен, используем "Player" по умолчанию
        if (string.IsNullOrEmpty(playerTag))
        {
            playerTag = "Player";
        }
    }

    // Метод для загрузки сцены (можно вызывать извне)
    public void LvL2()
    {
        StartCoroutine(LoadSceneWithDelay());
    }

    // Автоматически срабатывает при входе в триггер
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Проверяем, что вошел объект с нужным тегом
        if (other.CompareTag(playerTag))
        {
            Debug.Log($"Игрок вошел в триггер перехода на сцену {sceneToLoad}");
            LvL2(); // Загружаем сцену с задержкой
        }
    }

    // Дополнительно: можно добавить обработку столкновений
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Если нужно обрабатывать обычные столкновения, а не триггеры
        if (collision.gameObject.CompareTag(playerTag))
        {
            Debug.Log($"Игрок столкнулся с объектом перехода на сцену {sceneToLoad}");
            LvL2();
        }
    }

    // Загрузка сцены с задержкой
    IEnumerator LoadSceneWithDelay()
    {
        // Ждем указанное время
        yield return new WaitForSeconds(transitionDelay);

        // Загружаем сцену
        SceneManager.LoadScene(sceneToLoad);
    }
}