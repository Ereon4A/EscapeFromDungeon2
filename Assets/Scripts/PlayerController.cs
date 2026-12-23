using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Players;
using UnityEngine;
using VContainer;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    private PlayerInputReader _input;
    private PlayerHud _hud;

    [Inject]
    public void Construct(PlayerInputReader input, PlayerHud hud)
    {
        _input = input;
        _hud = hud;
    }

    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float mouseSensitivity = 2f;
    private float currentSpeed;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 20f; // Drain per second (enough for 5 s of running)
    public float staminaRegenRate = 15f; // Regeneration per second
    private float currentStamina;
    private bool isExhausted = false; // Out of breath

    [Header("Footstep Sounds")]
    public AudioSource audioSource;
    public AudioClip[] footstepSounds;
    private float nextFootstepTime;
    public float walkStepDelay = 0.6f;
    public float runStepDelay = 0.35f;
    private float currentStepDelay;

    private CharacterController controller;
    private Camera playerCamera;
    private float xRotation = 0f;

    /// <summary>How far the player looks up or down, in degrees.</summary>
    public float Pitch => xRotation;
    private Animator animator;

    private bool isAdrenalineActive = false;

    void Start()
    {
        currentSpeed = walkSpeed;
        currentStepDelay = walkStepDelay;
        currentStamina = maxStamina;

        _hud.ShowStamina(currentStamina, maxStamina);

        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();
        animator = GetComponentInChildren<Animator>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        float currentSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 100f);

        // 1. Camera look. Mouse delta does not depend on deltaTime,
        // so skip it explicitly while the game is paused or over (timeScale 0).
        if (Time.timeScale > 0f)
        {
            Vector2 look = _input.ReadLookDegrees(currentSensitivity, Time.deltaTime);

            xRotation -= look.y;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * look.x);
        }

        // 2. Movement input (WASD / left stick)
        Vector2 moveInput = _input.Move;
        float x = moveInput.x;
        float z = moveInput.y;
        bool isMoving = (x != 0 || z != 0);

        // --- Stamina and running ---
        bool tryToRun = _input.IsSprintHeld;
        bool isRunning = false;

        // Run while Sprint is held, moving, not exhausted and no adrenaline
        if (tryToRun && isMoving && !isExhausted && !isAdrenalineActive)
        {
            isRunning = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;

            if (currentStamina <= 0)
            {
                currentStamina = 0;
                isExhausted = true; // Exhausted: running disabled
            }
        }
        else
        {
            // Regenerate stamina (walking or standing)
            if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                if (currentStamina >= maxStamina) currentStamina = maxStamina;

                // Can run again after recovering at least 20%
                if (currentStamina > maxStamina * 0.2f)
                {
                    isExhausted = false;
                }
            }
        }

        // Update the slider
        _hud.ShowStamina(currentStamina, maxStamina);

        // Set speed and footstep delay
        if (!isAdrenalineActive)
        {
            currentSpeed = isRunning ? runSpeed : walkSpeed;
        }
        currentStepDelay = isRunning ? runStepDelay : walkStepDelay;

        // 3. Movement
        Vector3 move = transform.right * x + transform.forward * z;
        move.y = -2f; // Gravity

        controller.Move(move * currentSpeed * Time.deltaTime);

        // Animation
        float moveAmount = new Vector2(x, z).magnitude;
        if (animator != null) animator.SetFloat("Speed", moveAmount);

        // Footsteps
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