using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using System.Collections;
using System.Collections.Generic;
public class Spell : MonoBehaviour
{

    public PlayerMagicSystem playerMagicSystem;
    public SpellScriptableObject SpellToCast;
    private Rigidbody myRigidbody;
    private AudioSource audioSource;
    private Vector3 forward;
    private Transform target;

    private float spawnProtectionTime = 0.15f;
    private float spawnTimer = 0f;

    //Meteor storm specific 
    private HashSet<EnemyScript> meteorStormEnemies = new HashSet<EnemyScript>();
    private bool meteorStormActive = false;
    private Coroutine meteorStormDamageRoutine;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerMagicSystem = FindFirstObjectByType<PlayerMagicSystem>();
        audioSource = GetComponent<AudioSource>();

        if (SpellToCast.spellName == SpellName.MagicMissile)
        {
            FindTarget();
        }

        if (SpellToCast.spellType == SpellType.Aerial)
        {
            if (SpellToCast.spellName == SpellName.MeteorStorm)
            {
                meteorStormDamageRoutine = StartCoroutine(MeteorStormRoutine());
                if (SpellToCast.startAudioClip != null)
                    StartCoroutine(MeteorStormRandomExplosions());
            }
            else
            {
                StartCoroutine(AerialImpactRoutine());
            }
        }
    }

    private void FindTarget()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, SpellToCast.DetectionRadius);
        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;

        foreach (var hit in hits)
        {
            if (hit.CompareTag("EnemyHitBox") || hit.CompareTag("Enemy"))
            {
                float distance = Vector3.Distance(transform.position, hit.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestEnemy = hit.transform;
                }
            }
        }

        target = closestEnemy;
    }

    private void Awake()
    {
        if (SpellToCast.ColliderType != SpellColliderType.None && SpellToCast.spellName != SpellName.MeteorStorm)
        {
            myRigidbody = GetComponent<Rigidbody>();
            myRigidbody.isKinematic = true;
        }
        audioSource = GetComponent<AudioSource>();

        forward = Camera.main.transform.forward;

        // Apply collider based on spell type
        switch (SpellToCast.ColliderType)
        {
            case SpellColliderType.Sphere:
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = SpellToCast.SpellRadius * SpellToCast.sizeMultiplier;

                sphere.isTrigger = true;
                break;

            case SpellColliderType.Capsule:
                CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
                capsule.isTrigger = true;
                capsule.radius = SpellToCast.SpellRadius * SpellToCast.sizeMultiplier;
                capsule.height = SpellToCast.sizeMultiplier * SpellToCast.sizeMultiplier;
                break;

                //case SpellColliderType.Box:
                //    BoxCollider box = gameObject.AddComponent<BoxCollider>();
                //    box.isTrigger = true;
                //    box.size = new Vector3(SpellToCast.SpellRadius, SpellToCast.SpellRadius, SpellToCast.SpellLength);
                //    break;
        }
        

        // Scale the spell object
        transform.localScale = new Vector3(
            transform.localScale.x * SpellToCast.sizeMultiplier,
            transform.localScale.y * SpellToCast.sizeMultiplier,
            transform.localScale.z * SpellToCast.sizeMultiplier
        );


        // Scale explosion radius
        SpellToCast.ExplosionRadius *= SpellToCast.sizeMultiplier;

        // Play start audio clip

        if (SpellToCast.startAudioClip != null && SpellToCast.spellName != SpellName.MeteorStorm)
        {
            audioSource.PlayOneShot(SpellToCast.startAudioClip);
        }

        Destroy(this.gameObject, SpellToCast.Lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (SpellToCast.spellName == SpellName.MeteorStorm)
        {
            HandleMeteorStormEnter(other);
            return;
        }
        if (SpellToCast.spellType == SpellType.Aerial)
            return;

        if (spawnTimer < spawnProtectionTime)
            return;

        if (other.transform.root.CompareTag("Player"))
        {
            return;
        }

        Debug.Log($"Spell hit: {other.name} (Tag: {other.tag})");


        EnemyScript enemyObj;
                
        // Handle splash damage
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, SpellToCast.ExplosionRadius);
        foreach (Collider hit in hitColliders)
        {
            if (hit.CompareTag("EnemyHitBox"))
            {
                Debug.Log($"Checking splash hit for {hit.name}");
                float finalDamage = SpellToCast.ExplosionDamage * playerMagicSystem.boostDamageFactor;
                enemyObj = hit.GetComponentInParent<EnemyScript>();
                enemyObj.TakeDamage(finalDamage);
                Debug.Log($"Splash hit {hit.name} for {finalDamage} damage");
            }
        }


        // Apply direct damage to enemy
        if (other.CompareTag("EnemyHitBox")) 
        {
            enemyObj = other.GetComponentInParent<EnemyScript>();
            float finalDamage = SpellToCast.Damage * playerMagicSystem.boostDamageFactor;
            Debug.Log("Spell hit enemy: " + other.gameObject.name + "with" + finalDamage);
            enemyObj.TakeDamage(finalDamage);
            
            switch (SpellToCast.spellName)
            {
                case SpellName.IceBolt:
                    enemyObj.AffectMovement(SpellToCast.SlowFactor, SpellToCast.SlowDuration);
                    break;
            }
        }

        Explode();
    }

    private void Explode()
    {
        DealExplosionDamage();
        PlayImpactEffects();
        Destroy(gameObject);
    }

    private void DealExplosionDamage()
    {
        EnemyScript enemyObj;

        // Splash damage around impact point
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, SpellToCast.ExplosionRadius);
        foreach (Collider hit in hitColliders)
        {
            if (hit.CompareTag("EnemyHitBox"))
            {
                Debug.Log($"Checking splash hit for {hit.name}");
                enemyObj = hit.GetComponentInParent<EnemyScript>();
                if (enemyObj != null)
                {
                    float damage = SpellToCast.ExplosionDamage;
                    enemyObj.TakeDamage(damage);
                    Debug.Log($"Splash hit {hit.name} for {damage} damage");
                }
            }
        }
    }

    private void PlayImpactEffects()
    {
        if (SpellToCast.collideAudioClip != null)
        {
            AudioSource.PlayClipAtPoint(SpellToCast.collideAudioClip, transform.position);
        }

        if (SpellToCast.ProjectileExplosionParticleSystem != null)
        {
            GameObject explosion = Instantiate(SpellToCast.ProjectileExplosionParticleSystem, transform.position, Quaternion.identity);
            ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
                Destroy(explosion, ps.main.duration); // destroy after particle finishes
            }
            else
            {
                Destroy(explosion, 2f); // fallback
            }
        }
    }

    private IEnumerator AerialImpactRoutine()
    {
        float impactTime = SpellToCast.DelayBeforeImpact;   // e.g. 2.0
        float audioLead = SpellToCast.AudioLeadTime;
        float audioTime = Mathf.Max(0f, impactTime - audioLead); // e.g. 1.5

        // Wait until it's time to play the warning/impact sound
        yield return new WaitForSeconds(audioTime);

        // Play the audio WITHOUT destroying or doing damage yet
        if (SpellToCast.collideAudioClip != null)
        {
            Debug.Log("Playing aerial pre-impact sound");
            AudioSource.PlayClipAtPoint(SpellToCast.collideAudioClip, transform.position);
        }

        //// Wait the remaining time until the actual impact
        //float remaining = impactTime - audioTime;           // usually == audioLead
        //if (remaining > 0f)
        //    yield return new WaitForSeconds(remaining);

        //Debug.Log("Aerial spell impact at " + transform.position);

        // Now do the explosion and destroy the object
        DoAerialImpact();
    }

    private void DoAerialImpact()
    {
        // Reuse your existing damage logic but avoid double-playing the sound
        DealExplosionDamage();    // splash damage

        // Play only VFX here, since we already played audio above:
        if (SpellToCast.ProjectileExplosionParticleSystem != null)
        {
            GameObject explosion = Instantiate(
                SpellToCast.ProjectileExplosionParticleSystem,
                transform.position,
                Quaternion.identity
            );

            ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
                Destroy(explosion, ps.main.duration);
            }
            else
            {
                Destroy(explosion, 2f);
            }
        }

        //Destroy(gameObject);
    }

    private void HandleMeteorStormEnter(Collider other)
    {
        if (!meteorStormActive)
            return;

        if (other.transform.root.CompareTag("Player"))
            return;

        if (other.CompareTag("EnemyHitBox"))
        {
            Debug.Log("Meteor Storm hit enemy: " + other.gameObject.name);
            EnemyScript enemy = other.GetComponentInParent<EnemyScript>();
            if (enemy != null)
            {
                // Track this enemy as being inside the storm
                meteorStormEnemies.Add(enemy);

                // Immediate damage when they enter the AOE
                float entryDamage = SpellToCast.Damage * playerMagicSystem.boostDamageFactor;
                enemy.TakeDamage(entryDamage);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (SpellToCast != null &&
            SpellToCast.spellName == SpellName.MeteorStorm &&
            other.CompareTag("EnemyHitBox"))
        {
            EnemyScript enemy = other.GetComponentInParent<EnemyScript>();
            if (enemy != null)
            {
                meteorStormEnemies.Remove(enemy);
            }
        }
    }
    private IEnumerator MeteorStormRoutine()
    {
        float delay = Mathf.Max(0f, SpellToCast.DelayBeforeImpact);
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        meteorStormActive = true;

        // Initial scan of enemies already inside the AOE
        Collider[] hits = Physics.OverlapSphere(transform.position, SpellToCast.SpellRadius * SpellToCast.sizeMultiplier);
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("EnemyHitBox"))
            {
                EnemyScript enemy = hit.GetComponentInParent<EnemyScript>();
                if (enemy != null)
                {
                    meteorStormEnemies.Add(enemy);

                    float entryDamage = SpellToCast.Damage * playerMagicSystem.boostDamageFactor;
                    enemy.TakeDamage(entryDamage);
                }
            }
        }

        float duration = Mathf.Max(0f, SpellToCast.Lifetime - delay);
        float elapsed = 0f;
        float tickInterval = 0.5f;

        while (elapsed < duration)
        {
            ApplyMeteorStormTickDamage();
            yield return new WaitForSeconds(tickInterval);
            elapsed += tickInterval;
        }

        meteorStormActive = false;
        meteorStormEnemies.Clear();
    }

    private void ApplyMeteorStormTickDamage()
    {
        if (!meteorStormActive || meteorStormEnemies.Count == 0)
            return;

        float tickDamage = SpellToCast.Damage * playerMagicSystem.boostDamageFactor;

        // Copy to avoid collection modification issues if enemies die mid-loop
        var snapshot = new List<EnemyScript>(meteorStormEnemies);
        foreach (var enemy in snapshot)
        {
            if (enemy == null)
            {
                meteorStormEnemies.Remove(enemy);
                continue;
            }

            enemy.TakeDamage(tickDamage);
        }
    }

    private IEnumerator MeteorStormRandomExplosions()
    {
        // A safe window — the spell object is destroyed after SpellToCast.Lifetime anyway
        float lifetime = SpellToCast.Lifetime;
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            // Random delay between sounds (tweak these)
            float delay = Random.Range(0.1f, .3f);
            yield return new WaitForSeconds(delay);
            elapsed += delay;

            // Play sound
            if (SpellToCast.startAudioClip != null)
                audioSource.PlayOneShot(SpellToCast.startAudioClip);
        }
    }


    // Update is called once per frame
    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (SpellToCast.spellType == SpellType.Aerial)
            return;

        if (SpellToCast.spellType == SpellType.Projectile)
        {
            if (SpellToCast.spellName == SpellName.MagicMissile && target != null)
            {
                // Rotate toward target smoothly
                Vector3 direction = (target.position - transform.position).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, SpellToCast.HomingStrength * Time.deltaTime);
            }
            else if (SpellToCast.spellName == SpellName.MagicMissile && target == null)
            {
                FindTarget();
            }

            // Move forward
            if (SpellToCast.Speed > 0)
                transform.Translate(Vector3.forward * SpellToCast.Speed * Time.deltaTime, Space.Self);
        }

    }

    private void OnDrawGizmos()
    {
        if (SpellToCast == null) return;

        Gizmos.color = Color.cyan;

        if (SpellToCast.spellName == SpellName.SkyShatter) // to scale up, need to incrase prefab scale and the explosion radius
        {
            //Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
            //Gizmos.DrawSphere(transform.position, SpellToCast.ExplosionRadius);

            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, SpellToCast.ExplosionRadius);
        }

        switch (SpellToCast.ColliderType)
        {
            case SpellColliderType.Sphere:
                Gizmos.DrawWireSphere(transform.position, SpellToCast.SpellRadius * SpellToCast.sizeMultiplier);
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, SpellToCast.ExplosionRadius);
                break;

            case SpellColliderType.Capsule:
                Vector3 p1 = transform.position + transform.forward * (SpellToCast.SpellLength / 2);
                Vector3 p2 = transform.position - transform.forward * (SpellToCast.SpellLength / 2);
                Gizmos.DrawWireSphere(p1, SpellToCast.SpellRadius * SpellToCast.sizeMultiplier);
                Gizmos.DrawWireSphere(p2, SpellToCast.SpellRadius * SpellToCast.sizeMultiplier);
                Gizmos.DrawLine(p1 + transform.up * SpellToCast.SpellRadius, p2 + transform.up * SpellToCast.SpellRadius);
                Gizmos.DrawLine(p1 - transform.up * SpellToCast.SpellRadius, p2 - transform.up * SpellToCast.SpellRadius);
                break;
        }
    }
}
