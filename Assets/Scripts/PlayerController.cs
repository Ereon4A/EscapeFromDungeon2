using UnityEngine;
using UnityEngine.UI; // Додано для роботи зі слайдером

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Налаштування руху")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float mouseSensitivity = 2f;
    private float currentSpeed;

    [Header("Стаміна (Витривалість)")]
    public Slider staminaSlider; // Повзунок на екрані
    public float maxStamina = 100f;
    public float staminaDrainRate = 20f; // Як швидко витрачається (вистачить на 5 сек бігу)
    public float staminaRegenRate = 15f; // Як швидко відновлюється
    private float currentStamina;
    private bool isExhausted = false; // Чи захекався гравець

    [Header("Звуки кроків")]
    public AudioSource audioSource;
    public AudioClip[] footstepSounds;
    private float nextFootstepTime;
    public float walkStepDelay = 0.6f;
    public float runStepDelay = 0.35f;
    private float currentStepDelay;

    private CharacterController controller;
    private Camera playerCamera;
    private float xRotation = 0f;
    private Animator animator;

    private bool isAdrenalineActive = false;

    void Start()
    {
        currentSpeed = walkSpeed;
        currentStepDelay = walkStepDelay;
        currentStamina = maxStamina;

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }

        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();
        animator = GetComponentInChildren<Animator>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // 1. Обертання камери (Миша)
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);

        // 2. Отримуємо значення кнопок руху (WASD)
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        bool isMoving = (x != 0 || z != 0);

        // --- ЛОГІКА СТАМІНИ ТА БІГУ ---
        bool tryToRun = Input.GetKey(KeyCode.LeftShift);
        bool isRunning = false;

        // Біжимо, якщо натиснутий Shift, ми рухаємось, не захекались і нема адреналіну
        if (tryToRun && isMoving && !isExhausted && !isAdrenalineActive)
        {
            isRunning = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;

            if (currentStamina <= 0)
            {
                currentStamina = 0;
                isExhausted = true; // Захекалися, біг вимикається
            }
        }
        else
        {
            // Відновлення стаміни (коли йдемо або стоїмо)
            if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                if (currentStamina >= maxStamina) currentStamina = maxStamina;

                // Можна знову бігти, коли відновилося хоча б 20%
                if (currentStamina > maxStamina * 0.2f)
                {
                    isExhausted = false;
                }
            }
        }

        // Оновлюємо слайдер
        if (staminaSlider != null) staminaSlider.value = currentStamina;

        // Встановлюємо швидкість та затримку кроків
        if (!isAdrenalineActive)
        {
            currentSpeed = isRunning ? runSpeed : walkSpeed;
        }
        currentStepDelay = isRunning ? runStepDelay : walkStepDelay;

        // 3. Рух
        Vector3 move = transform.right * x + transform.forward * z;
        move.y = -2f; // Гравітація

        controller.Move(move * currentSpeed * Time.deltaTime);

        // Анімація
        float moveAmount = new Vector2(x, z).magnitude;
        if (animator != null) animator.SetFloat("Speed", moveAmount);

        // Звуки кроків
        if (isMoving && Time.time > nextFootstepTime)
        {
            PlayFootstep();
        }
    }

    void PlayFootstep()
    {
        if (footstepSounds.Length == 0 || !audioSource.enabled) return;

        int randomIndex = Random.Range(0, footstepSounds.Length);
        AudioClip clip = footstepSounds[randomIndex];
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip);

        nextFootstepTime = Time.time + currentStepDelay;
    }

    public void ActivateAdrenaline(float speedMultiplier, float duration)
    {
        if (!isAdrenalineActive)
        {
            StartCoroutine(AdrenalineRoutine(speedMultiplier, duration));
        }
    }

    private System.Collections.IEnumerator AdrenalineRoutine(float multiplier, float duration)
    {
        isAdrenalineActive = true;
        float originalSpeed = currentSpeed;
        currentSpeed = runSpeed * multiplier;

        yield return new WaitForSeconds(duration);

        currentSpeed = originalSpeed;
        isAdrenalineActive = false;
    }
}