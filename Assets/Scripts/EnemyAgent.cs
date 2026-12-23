using UnityEngine;
using UnityEngine.AI;
using EscapeFromDungeon.Players;
using EscapeFromDungeon.Run;
using VContainer;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAgent : MonoBehaviour
{
    private IGameFlow _gameFlow;
    private PlayerRegistry _players;

    [Inject]
    public void Construct(IGameFlow gameFlow, PlayerRegistry players)
    {
        _gameFlow = gameFlow;
        _players = players;
    }

    private NavMeshAgent agent;
    private Animator animator;
    private Transform player; // For now each machine runs its own enemies, which only hunt its own player

    [Header("Patrol Settings")]
    public float wanderRadius = 15f;
    public float wanderTimer = 5f;
    private float timer;

    [Header("Vision Settings")]
    public float sightRange = 10f;

    [Header("Speed Settings")]
    public float walkSpeed = 1f;
    public float runSpeed = 5f;

    [Header("Zombie Sounds")]
    public AudioSource enemyAudio;
    public AudioClip[] growlSounds; // Random growl sounds
    private float soundTimer;
    public AudioClip[] footstepSounds; // Zombie footstep sounds
    public AudioClip chaseSound;       // Loud sound when the player is spotted

    private float enemyFootstepTimer = 0f;
    private bool isChasing = false; // So the chase sound plays only once
    private bool hasCaughtPlayer = false; // Stops the enemy after the catch

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        timer = wanderTimer;

        GoToRandomPoint();
        animator = GetComponentInChildren<Animator>();

        // First growl after a random delay (2 to 5 seconds)
        soundTimer = Random.Range(2f, 5f);
    }

    void Update()
    {
        // Update keeps running at timeScale 0, so stop here once the player is caught
        if (hasCaughtPlayer) return;

        // Players spawn after the level, so there may be none yet
        if (player == null && _players.Local != null) player = _players.Local.transform;

        if (player != null)
        {
            if (animator != null)
            {
                animator.SetFloat("Speed", agent.velocity.magnitude);
            }

            float distanceToPlayer = Vector3.Distance(transform.position, player.position);

            // Death check:
            // Distance is within stoppingDistance (2 m) plus a small tolerance
            if (distanceToPlayer <= agent.stoppingDistance + 0.1f)
            {
                KillPlayer();
                return; // Stop further logic
            }

            if (CanSeePlayer())
            {
                ChasePlayer();
            }
            else
            {
                Wander();
            }

            // Zombie footsteps (while moving)
            if (agent.velocity.magnitude > 0.1f)
            {
                enemyFootstepTimer -= Time.deltaTime;
                if (enemyFootstepTimer <= 0)
                {
                    // Play a random footstep
                    if (footstepSounds.Length > 0 && enemyAudio != null)
                    {
                        int randIdx = Random.Range(0, footstepSounds.Length);
                        // PlayOneShot lets sounds overlap
                        enemyAudio.PlayOneShot(footstepSounds[randIdx], 0.5f); // 0.5f - a bit quieter than the growl
                    }

                    // Faster steps while chasing
                    enemyFootstepTimer = (agent.speed == runSpeed) ? 0.3f : 0.6f;
                }
            }
        }

        // Random growl timer
        if (soundTimer > 0)
        {
            soundTimer -= Time.deltaTime;
        }
        else
        {
            PlayRandomGrowl();
            // Next growl in 4-8 seconds
            soundTimer = Random.Range(4f, 8f);
        }

        // --- Muffle sound behind walls ---
        if (enemyAudio != null && player != null)
        {
            float distanceToPlayerForAudio = Vector3.Distance(transform.position, player.position);

            // Player is within hearing range
            if (distanceToPlayerForAudio <= enemyAudio.maxDistance)
            {
                // Direction from zombie to player (raised to avoid hitting the floor)
                Vector3 startPos = transform.position + Vector3.up * 1f;
                Vector3 targetPos = player.position + Vector3.up * 1f;
                Vector3 dirToPlayer = targetPos - startPos;

                // Raycast
                if (Physics.Raycast(startPos, dirToPlayer, out RaycastHit hit, distanceToPlayerForAudio))
                {
                    // Ray hit something other than the player (a wall)
                    if (!hit.transform.CompareTag("Player"))
                    {
                        enemyAudio.volume = 0.2f; // Muffled: 20% volume
                    }
                    else
                    {
                        enemyAudio.volume = 1f; // Line of sight: full volume
                    }
                }
            }
        }
    }

    void KillPlayer()
    {
        hasCaughtPlayer = true;
        Debug.Log("The enemy caught you! Progress lost.");

        _gameFlow.GameOver();
    }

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
        // Just spotted the player (was not chasing before)
        if (!isChasing)
        {
            isChasing = true;
            if (enemyAudio != null && chaseSound != null)
            {
                // Play the chase scream
                enemyAudio.PlayOneShot(chaseSound, 1f);
            }
        }

        agent.speed = runSpeed;
        agent.SetDestination(player.position);
    }

    void Wander()
    {
        isChasing = false; // Reset chase state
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
            // Pick a random sound
            int randomIndex = Random.Range(0, growlSounds.Length);
            enemyAudio.PlayOneShot(growlSounds[randomIndex]);
        }
    }


}