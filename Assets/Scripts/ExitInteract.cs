using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitInteract : MonoBehaviour
{
    // Called when something enters the exit trigger
    void OnTriggerEnter(Collider other)
    {
        // Only the player can use the exit
        if (other.CompareTag("Player"))
        {
            // Go one floor down
            CaveGenerator.currentFloor--;

            if (CaveGenerator.currentFloor <= 0)
            {
                // Floor 0 or below means victory
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.Victory();
                }
            }
            else
            {
                // Otherwise save progress and load the next floor
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SaveGameProgress();
                }
                PlayerInventory.hasMap = false;
                PlayerPrefs.SetInt("SavedHasMap", 0);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}