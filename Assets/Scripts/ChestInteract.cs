using UnityEngine;

public class ChestInteract : MonoBehaviour
{
    [Header("Візуал скриньки")]
    public GameObject closedModel;
    public GameObject openModel;

    private bool isOpened = false;
    private bool isPlayerNear = false; // Чи стоїть гравець у зоні скриньки?

    void Update()
    {
        // Перевіряємо три речі: чи гравець поруч, чи скринька ще закрита, і чи натиснута кнопка E
        if (isPlayerNear && !isOpened && Input.GetKeyDown(KeyCode.E))
        {
            OpenChest();
        }
    }

    // Коли гравець ПІДХОДИТЬ до скриньки (входить у тригер)
    void OnTriggerEnter(Collider other)
    {
        // ВАЖЛИВО: Переконайся, що твій об'єкт гравця має Tag "Player" в Інспекторі!
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
        }
    }

    // Коли гравець ВІДХОДИТЬ від скриньки (виходить з тригера)
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
        }
    }

    // Сам процес відкриття
    void OpenChest()
    {
        isOpened = true;

        if (closedModel != null) closedModel.SetActive(false);
        if (openModel != null) openModel.SetActive(true);

        AudioSource chestAudio = GetComponent<AudioSource>();
        if (chestAudio != null) chestAudio.Play();

        // --- ВИДАЧА ЛУТУ ---
        // Шукаємо інвентар на гравці
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null)
        {
            // Розумний дроп:
            // Якщо карти ще немає, даємо її з ймовірністю 30%.
            // Але якщо це остання відкрита скриня, і карти досі немає - гарантовано даємо карту!
            int rand = Random.Range(0, 100);

            if (!PlayerInventory.hasMap && rand < 30)
            {
                inventory.AddItem("Map");
            }
            else if (rand >= 30 && rand < 70)
            {
                inventory.AddItem("Battery");
            }
            else
            {
                inventory.AddItem("Adrenaline");
            }
        }

        isPlayerNear = false;
        GetComponent<Collider>().enabled = false;
    }
}