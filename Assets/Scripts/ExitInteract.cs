using UnityEngine;
using UnityEngine.SceneManagement; // ќбов'€зкова б≥бл≥отека дл€ завантаженн€ сцен

public class ExitInteract : MonoBehaviour
{
    // ÷ей метод автоматично спрацьовуЇ, коли хтось входить у зону тригера
    void OnTriggerEnter(Collider other)
    {
        // ѕерев≥р€Їмо, чи це саме √равець торкнувс€ виходу
        if (other.CompareTag("Player"))
        {
            // —пускаЇмос€ на поверх нижче
            CaveGenerator.currentFloor--;

            if (CaveGenerator.currentFloor <= 0)
            {
                // якщо поверх 0 або нижче Ч це ѕ≈–≈ћќ√ј!
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.Victory();
                }
            }
            else
            {
                // якщо поверх ще не 0 Ч граЇмо дал≥, збер≥гаЇмо прогрес ≥ завантажуЇмо новий р≥вень
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SaveGameProgress();
                }
                PlayerInventory.hasMap = false;
                PlayerPrefs.SetInt("SavedHasMap", 0);
                // “в≥й старий код завантаженн€ сцени (наприклад: SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}