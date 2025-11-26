using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnemyScript : MonoBehaviour
{
    private Animator animator;
    private Transform player;
    private Rigidbody rb;
    private bool isChasing = false;
    private bool isDead = false;

    [Header("Movement")]
    public float speed = 3f;
    public float stopDistance = 1.5f;
    public float rotationSpeed = 2f;

    private float originalSpeed = 3f;
    private float originalRotationSpeed = 3f;
    private Coroutine speedRoutine;

    [Header("Vision")]
    public float visionRange = 18f;
    public float visionAngle = 75f;

    [Header("Combat")]
    public float damage = 10;
    public float health = 40;

    [Header("Loot")]
    public GameObject goldPrefab;

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("Rigidbody is missing on the enemy! Adding one dynamically.");
            rb = gameObject.AddComponent<Rigidbody>();
        }

        rb.useGravity = true; // Ensure gravity is enabled
        rb.isKinematic = false; // Ensure physics interactions are enabled
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; // Lock rotation on X and Z axes

        player = GameObject.FindGameObjectWithTag("Player")?.transform;

        originalSpeed = speed;
        originalRotationSpeed = rotationSpeed;
    }

    void Update()
    {
        if (player == null) return;

        if (!isChasing)
            CheckForPlayer();

        if (isChasing)
            ChasePlayer();
    }

    void CheckForPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        float angle = Vector3.Angle(transform.forward, toPlayer);

        if (toPlayer.magnitude <= visionRange && angle <= visionAngle / 2f)
        {
            if (Physics.Raycast(transform.position + Vector3.up, toPlayer.normalized, out RaycastHit hit, visionRange))
            {
                if (hit.transform.CompareTag("Player"))
                {
                    isChasing = true;
                    if (animator) animator.SetBool("isPlayerNear", true);
                    return;
                }
            }
        }

        // wander
        if (!isChasing)
        {
            Vector3 toCenter = Vector3.zero - transform.position;
            Vector3 randomOffset = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            Vector3 wanderDirection = (toCenter + randomOffset).normalized;

            Quaternion lookRot = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(wanderDirection),
                Time.deltaTime * rotationSpeed
            );
            transform.rotation = lookRot;

            rb.MovePosition(transform.position + wanderDirection * (speed * 0.5f) * Time.deltaTime); // Move slower while wandering
        }
    }

    void ChasePlayer()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > stopDistance)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            dir.y = 0;

            if (dir != Vector3.zero)
            {
                Quaternion lookRot = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(dir),
                    Time.deltaTime * rotationSpeed
                );
                transform.rotation = lookRot;
            }

            rb.MovePosition(transform.position + dir * speed * Time.deltaTime);

            if (animator) animator.SetBool("isPlayerNear", true);
        }
        else
        {
            if (animator) animator.SetBool("isPlayerNear", false);
        }
    }

    public void TakeDamage(float dmg)
    {
        health -= dmg;

        Debug.Log($"Mummy took {dmg} damage, remaining health: {health}");
        if (health <= 0)
            Die();
    }

    public void AffectMovement(float speedFactor, float duration)
    {
        if (speedRoutine != null)
            StopCoroutine(speedRoutine);

        speedRoutine = StartCoroutine(ApplySlow(speedFactor, duration));
    }

    private IEnumerator ApplySlow(float speedFactor, float duration)
    {
        speed = originalSpeed * speedFactor;
        rotationSpeed = originalRotationSpeed * speedFactor;

        yield return new WaitForSeconds(duration);

        // Restore original values
        speed = originalSpeed;
        rotationSpeed = originalRotationSpeed;

        speedRoutine = null;
    }



    void Die()
    {
        if (isDead) return; // Prevent multiple calls
        isDead = true;

        Debug.Log("Enemy died, dropping gold...");

        if (goldPrefab != null)
            Instantiate(goldPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);

        if (animator)
            animator.SetTrigger("Die"); // optional death anim

        Destroy(gameObject, 0.2f); // small delay to finish animation
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            Debug.Log($"Mummy dealt {damage} damage to player!");
    }
}






