using UnityEngine;

public class MummyScript : MonoBehaviour
{
    private Animator animator;
    private Transform player;
    private bool isChasing = false;

    [Header("Movement")]
    public float speed = 3f;
    public float stopDistance = 1.5f;
    public float rotationSpeed = 2f;

    [Header("Vision")]
    public float visionRange = 18f;
    public float visionAngle = 75f;

    [Header("Combat")]
    public int damage = 10;
    public int health = 40;

    [Header("Loot")]
    public GameObject goldPrefab;

    void Start()
    {
        animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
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
                }
            }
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

            transform.position += dir * speed * Time.deltaTime;

            if (animator) animator.SetBool("isPlayerNear", true);
        }
        else
        {
            if (animator) animator.SetBool("isPlayerNear", false);
        }
    }

    public void TakeDamage(int dmg)
    {
        health -= dmg;
        if (health <= 0)
            Die();
    }

    void Die()
    {
        if (goldPrefab)
            Instantiate(goldPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);

        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            Debug.Log($"Mummy dealt {damage} damage to player!");
    }
}
