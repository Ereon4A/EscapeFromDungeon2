using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement; // Додаємо для перезавантаження сцени

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAgent : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;
    public Transform player;

    [Header("Налаштування патрулювання")]
    public float wanderRadius = 15f;
    public float wanderTimer = 5f;
    private float timer;

    [Header("Налаштування зору")]
    public float sightRange = 10f;

    [Header("Налаштування швидкості")]
    public float walkSpeed = 1f;
    public float runSpeed = 5f;

    [Header("Звуки Зомбі")]
    public AudioSource enemyAudio;
    public AudioClip[] growlSounds; // Масив для кількох різних звуків
    private float soundTimer;
    public AudioClip[] footstepSounds; // Масив кроків зомбі
    public AudioClip chaseSound;       // Окремий гучний звук, коли помітив гравця

    private float enemyFootstepTimer = 0f;
    private bool isChasing = false; // Щоб звук погоні грав лише один раз

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        timer = wanderTimer;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        GoToRandomPoint();
        animator = GetComponentInChildren<Animator>();

        // Запускаємо перший звук через випадковий час (від 2 до 5 секунд)
        soundTimer = Random.Range(2f, 5f);
    }

    void Update()
    {
        if (player != null)
        {
            if (animator != null)
            {
                animator.SetFloat("Speed", agent.velocity.magnitude);
            }

            float distanceToPlayer = Vector3.Distance(transform.position, player.position);

            // ПЕРЕВІРКА НА СМЕРТЬ:
            // Якщо дистанція менша за stoppingDistance (наші 2 метри) + невелика похибка
            if (distanceToPlayer <= agent.stoppingDistance + 0.1f)
            {
                KillPlayer();
                return; // Зупиняємо подальшу логіку
            }

            if (CanSeePlayer())
            {
                ChasePlayer();
            }
            else
            {
                Wander();
            }

            // Звуки кроків зомбі (працюють, коли він рухається)
            if (agent.velocity.magnitude > 0.1f)
            {
                enemyFootstepTimer -= Time.deltaTime;
                if (enemyFootstepTimer <= 0)
                {
                    // Відтворюємо випадковий крок
                    if (footstepSounds.Length > 0 && enemyAudio != null)
                    {
                        int randIdx = Random.Range(0, footstepSounds.Length);
                        // Використовуємо PlayOneShot, щоб звуки накладалися
                        enemyAudio.PlayOneShot(footstepSounds[randIdx], 0.5f); // 0.5f - трохи тихіше за рик
                    }

                    // Якщо біжить (chasing) - кроки частіші
                    enemyFootstepTimer = (agent.speed == runSpeed) ? 0.3f : 0.6f;
                }
            }
        }

        // Логіка відтворення звуків
        if (soundTimer > 0)
        {
            soundTimer -= Time.deltaTime;
        }
        else
        {
            PlayRandomGrowl();
            // Наступний звук через 4-8 секунд
            soundTimer = Random.Range(4f, 8f);
        }

        // --- ЛОГІКА ПРИГЛУШЕННЯ ЗВУКУ ЗА СТІНАМИ ---
        if (enemyAudio != null && player != null)
        {
            float distanceToPlayerForAudio = Vector3.Distance(transform.position, player.position);

            // Якщо гравець взагалі в зоні чутності
            if (distanceToPlayerForAudio <= enemyAudio.maxDistance)
            {
                // Напрямок від зомбі до гравця (трохи піднятий, щоб не битися об підлогу)
                Vector3 startPos = transform.position + Vector3.up * 1f;
                Vector3 targetPos = player.position + Vector3.up * 1f;
                Vector3 dirToPlayer = targetPos - startPos;

                // Пускаємо промінь
                if (Physics.Raycast(startPos, dirToPlayer, out RaycastHit hit, distanceToPlayerForAudio))
                {
                    // Якщо промінь вдарився НЕ в гравця (значить, там стіна)
                    if (!hit.transform.CompareTag("Player"))
                    {
                        enemyAudio.volume = 0.2f; // Робимо звук тихим і глухим (20% від гучності)
                    }
                    else
                    {
                        enemyAudio.volume = 1f; // Пряма видимість - повна гучність
                    }
                }
            }
        }
    }

    void KillPlayer()
    {
        Debug.Log("ГНОМ ТЕБЕ ВПІЙМАВ! ПРОГРЕС ВТРАЧЕНО.");

        // Викликаємо екран смерті через GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    // Решта методів (CanSeePlayer, ChasePlayer, Wander, GoToRandomPoint) залишаються без змін
    bool CanSeePlayer()
    {
        Vector3 startPos = transform.position + Vector3.up * 0.5f;
        Vector3 targetPos = player.position + Vector3.up * 0.5f;
        Vector3 directionToPlayer = (targetPos - startPos).normalized;

        if (Physics.Raycast(startPos, directionToPlayer, out RaycastHit hit, sightRange))
        {
            if (hit.transform.CompareTag("Player")) return true;
        }
        return false;
    }

    void ChasePlayer()
    {
        // Якщо тільки-но помітив (до цього не гнався)
        if (!isChasing)
        {
            isChasing = true;
            if (enemyAudio != null && chaseSound != null)
            {
                // Граємо страшний крик
                enemyAudio.PlayOneShot(chaseSound, 1f);
            }
        }

        agent.speed = runSpeed;
        agent.SetDestination(player.position);
    }

    void Wander()
    {
        isChasing = false; // Скидаємо стан погоні
        agent.speed = walkSpeed;
        timer += Time.deltaTime;
        if ((!agent.pathPending && agent.remainingDistance < 0.5f) || timer >= wanderTimer)
        {
            GoToRandomPoint();
            timer = 0;
        }
    }

    void GoToRandomPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
        randomDirection += transform.position;
        NavMeshHit navHit;
        if (NavMesh.SamplePosition(randomDirection, out navHit, wanderRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(navHit.position);
        }
    }

    private void PlayRandomGrowl()
    {
        if (growlSounds.Length > 0 && enemyAudio != null)
        {
            // Вибираємо випадковий звук із масиву
            int randomIndex = Random.Range(0, growlSounds.Length);
            enemyAudio.PlayOneShot(growlSounds[randomIndex]);
        }
    }


}