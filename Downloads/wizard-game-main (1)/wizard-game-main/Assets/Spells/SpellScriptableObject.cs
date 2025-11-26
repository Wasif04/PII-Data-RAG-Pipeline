using JetBrains.Annotations;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

public enum SpellName
{
    Fireball,
    IceBolt,
    MagicMissile,
    Heal,
    Haste,
    Boost,
    SkyShatter,
    MeteorStorm

}

public enum SpellColliderType
{
    Sphere,
    Capsule,
    Box,
    None
}

public enum SpellType
{
    Projectile,
    Buff,
    Aerial,
}


[CreateAssetMenu(fileName = "New Spell", menuName = "Spell")]

public class SpellScriptableObject : ScriptableObject
{
    public SpellName spellName;
    public SpellType spellType;
    public SpellColliderType ColliderType;

    public float Lifetime = 2f;
    public float Speed = 5f;
    public float Damage = 10f;
    public float timeToCast = 1f;
    public float movementSpeedFactor = 0.5f;

    //Colliders
    public float SpellLength = 1f; // for capsule
    public float SpellRadius = .05f;
    public float sizeMultiplier = 1f;
    
    //Splash 
    public float ExplosionRadius = 2f;
    public float ExplosionDamage = 10f;

    //Magic Missile Specific
    public float HomingStrength = 2f;
    public float DetectionRadius = 2f;

    // Slow Effect Specific
    public float SlowFactor = 0f; 
    public float SlowDuration = 0f;

    // Buff specific, duration for this would be the Lifetime
    public float BuffFactor = 1f;
    public float SpeedFactor = 1f; // >= 1.0

    //Aerial Spell Specific
    public float DelayBeforeImpact = 0f;
    public float MaxRange = 0f;
    public float AudioLeadTime = 0f;   // seconds before impact to play sound
    public GameObject AoeIndicatorPrefab;

    public GameObject ProjectileExplosionParticleSystem;

    [Header("Audio Clips")]
    public AudioClip startAudioClip;
    public AudioClip collideAudioClip;

    [Header("Visuals")]
    public Sprite spellIcon;
    public string displayName;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
  

        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
