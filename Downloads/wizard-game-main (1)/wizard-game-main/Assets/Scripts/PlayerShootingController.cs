    using TMPro;
using UnityEngine;

public class PlayerShootingController : MonoBehaviour
{

    public GameObject spellPrefab;
    public Transform firePoint; // where the proj spawns
    public float spellShotSpeed;

    private float lastShotTime;
    public float shotCooldown = 0.5f; // Cooldown duration in seconds

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0) && Time.time >= lastShotTime + shotCooldown)
        {
            Shoot();
            lastShotTime = Time.time;
        }
    }

    private void Shoot()
    {
        if (!spellPrefab || !firePoint) return;

        GameObject spell = Instantiate(spellPrefab, firePoint.position, Quaternion.identity);
        Vector3 direction = Camera.main.transform.forward;

        Rigidbody rb = spell.GetComponent<Rigidbody>();
        rb.linearVelocity = direction * spellShotSpeed;
    }
}
