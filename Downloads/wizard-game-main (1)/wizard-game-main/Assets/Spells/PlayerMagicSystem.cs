using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerMagicSystem : MonoBehaviour
{

    public Spell[] spellsList;
    public Spell[] spellInventory;
    public Spell spellToCast;
    public Dictionary<SpellName, int> spellCounts = new Dictionary<SpellName, int>
    {
        { SpellName.Fireball, 8 },
        { SpellName.IceBolt, 12 },
        { SpellName.MagicMissile, 6},
        { SpellName.SkyShatter, 8 },
        { SpellName.MeteorStorm, 6 },
        { SpellName.Heal, 8 },
        { SpellName.Haste, 6 },
        { SpellName.Boost, 5 },
    };

    public Transform castPoint;
    public Transform buffPoint;
    public float timeBetweenCasts = 1f;
    private float currentCastTimer = 0f;
    private float currentChargeTime = 0f;

    //Haste Buff
    public float hasteFactor = 1f;
    private float originalHasteFactor = 1f;
    private Coroutine hasteRoutine;

    // Boost Buff
    public float boostDamageFactor = 1f;
    private float originalBoostDamageFactor = 1f;
    private Coroutine boostRoutine;


    private Coroutine magicMissileRoutine;

    private bool isCastingMagic = false;
    private bool isChargingSpell = false;

    [Header("Aerial Targeting")]
    [SerializeField] private LayerMask aerialGroundMask;  
    private GameObject activeAoeIndicator;
    private Vector3 currentAoePosition;
    private Camera mainCamera;
    private bool hasValidAoeTarget = false;
    [SerializeField] private float maxAerialRayDistance = 100f;
    [SerializeField] private float maxGroundCastHeight = 10f;
    [SerializeField] private float maxGroundCastDistance = 50f;
    // how steep of a surface is allowed (0 = straight up, 90 = vertical wall)
    [SerializeField, Range(0f, 89f)] private float maxAllowedSlopeAngle = 50f;


    [Header("UI")] 
    public Slider chargeBarSlider;
    public Image chargeBarFillImage;
    public Image currentSpellIcon;
    public Text currentSpellNameText;
    public Text currentSpellCountText;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;

    private bool isSpellWheelOpen = false;
    private int selectedWheelSpellIndex = 0;
    public GameObject radialSpellMenuUI;


    //Player
    private InputSystem_Actions playerControls;
    public PlayerMovement playerMovement;
    public PlayerBaseStats playerBaseStats;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        playerControls = new InputSystem_Actions();
        spellToCast = spellInventory[0];
        hasteFactor = originalHasteFactor;
        boostDamageFactor = originalBoostDamageFactor;

        maxAerialRayDistance = 100f;
        maxGroundCastHeight = 10f;
        maxGroundCastDistance = 50f;
        maxAllowedSlopeAngle = 50f;
        UpdateSpellUI();
    }

    void OnEnable()
    {
        playerControls.Enable();
    }

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerBaseStats = GetComponent<PlayerBaseStats>();
        mainCamera = Camera.main;

        if (chargeBarSlider != null)
        {
            chargeBarSlider.minValue = 0;
            chargeBarSlider.maxValue = 1; 
            chargeBarSlider.value = 0;
            chargeBarSlider.gameObject.SetActive(false); 
        }
    }

    private void UpdateSpellUI()
    {
        if (currentSpellIcon != null && spellToCast.SpellToCast.spellIcon != null)
        {
            currentSpellIcon.sprite = spellToCast.SpellToCast.spellIcon;
        }

        currentSpellNameText.text = spellToCast.SpellToCast.displayName;
        currentSpellCountText.text = spellCounts[spellToCast.SpellToCast.spellName].ToString();
    }


    // Update is called once per frame
    void Update()
    {
        bool isSpellCastHeldDown = playerControls.Player.SpellCast.ReadValue<float>() > 0.1;
        
        // Cancel ongoing Magic Missile cast if player moves
        if (magicMissileRoutine != null && spellToCast.SpellToCast.spellName == SpellName.MagicMissile)
        {
            Vector3 playerVelocity = playerMovement.GetComponent<CharacterController>().velocity;
            Vector2 flatVelocity = new Vector2(playerVelocity.x, playerVelocity.z);
            if (flatVelocity.magnitude > 0.1f)
            {
                StopCoroutine(magicMissileRoutine);
                magicMissileRoutine = null;
                isCastingMagic = false;
                Debug.Log("Magic Missile casting cancelled due to movement.");
            }
        }

        // Spell switching
        bool isQHeld = Input.GetKey(KeyCode.Q);
        //if (Input.GetKeyDown(KeyCode.Q) && !isSpellCastHeldDown && !isChargingSpell && !isCastingMagic)
        //{
        //    // Cancel any ongoing casting
        //    if (magicMissileRoutine != null)
        //    {
        //        StopCoroutine(magicMissileRoutine);
        //        magicMissileRoutine = null;
        //        isCastingMagic = false;
        //    }

        //    int currentSpellIndex = System.Array.IndexOf(spellInventory, spellToCast);
        //    int nextSpellIndex = (currentSpellIndex + 1) % spellInventory.Length;
        //    spellToCast = spellInventory[nextSpellIndex];
        //    Debug.Log("Switched to spell: " + spellToCast.SpellToCast.spellName);
        //    UpdateSpellUI();
        //}

        if (isQHeld)
        {
            // Cancel any ongoing casting
            if (magicMissileRoutine != null)
            {
                StopCoroutine(magicMissileRoutine);
                magicMissileRoutine = null;
                isCastingMagic = false;
            }

            if (!isSpellWheelOpen)
            {
                OpenSpellWheel();
            }
            UpdateSpellWheelSelection();
            return; // disables casting while wheel is open
        }
        else
        {
            if (isSpellWheelOpen)
            {
                CloseSpellWheel();
            }
        }

        // Start charging when button is held
        if (!isCastingMagic && isSpellCastHeldDown)
        {
            if (spellCounts[spellToCast.SpellToCast.spellName] > 0)
            {
                if (!isChargingSpell)
                {
                    isChargingSpell = true;
                    currentChargeTime = 0f;
                    Debug.Log("Started charging " + spellToCast.SpellToCast.spellName);

                    //Slow player down by movement factor
                    playerMovement.chargeFactor = spellToCast.SpellToCast.movementSpeedFactor;
                    playerMovement.RecalculateSpeed();

                    if (chargeBarSlider != null)
                    {
                        chargeBarSlider.gameObject.SetActive(true);
                    }
                }

                currentChargeTime += Time.deltaTime;

                if (spellToCast.SpellToCast.spellType == SpellType.Aerial)
                {
                    UpdateAerialTargeting();
                }

                if (chargeBarSlider != null)
                {
                    float chargePercent = Mathf.Clamp01(currentChargeTime / (spellToCast.SpellToCast.timeToCast * hasteFactor));
                    chargeBarSlider.value = chargePercent;
                    if (chargeBarFillImage != null)
                    {
                        if (chargePercent >= 1f)
                            chargeBarFillImage.color = Color.red;
                        else
                            chargeBarFillImage.color = Color.yellow;
                    }
                }
            }
            else
            {
                Debug.Log("Out of " + spellToCast.SpellToCast.spellName);
            }
        }

        // Cast spell when button is released
        if (!isSpellCastHeldDown && isChargingSpell)
        {

            // Always remove AOE indicator when we stop charging
            if (activeAoeIndicator != null)
            {
                Destroy(activeAoeIndicator);
                activeAoeIndicator = null;
            }

            if (currentChargeTime >= (spellToCast.SpellToCast.timeToCast * hasteFactor))
            {
                // Enough charge, cast the spell
                spellCounts[spellToCast.SpellToCast.spellName]--;
                UpdateSpellWheelCounts();
                Debug.Log("Casting Spell: " + spellToCast.SpellToCast.spellName);
                isCastingMagic = true;
                currentCastTimer = 0f;
                CastSpell();
            }
            else
            {
                Debug.Log("Charge cancelled for " + spellToCast.SpellToCast.spellName);
            }

            //restore player speed
            playerMovement.chargeFactor = 1f;
            playerMovement.RecalculateSpeed();

            // Reset charging
            isChargingSpell = false;
            currentChargeTime = 0f;
            if (chargeBarSlider != null)
            {
                chargeBarSlider.gameObject.SetActive(false);
                chargeBarSlider.value = 0;
                if (chargeBarFillImage != null)
                    chargeBarFillImage.color = Color.yellow;
            }
        }

        // Cooldown timer
        if (isCastingMagic)
        {
            currentCastTimer += Time.deltaTime;
            if (currentCastTimer >= timeBetweenCasts)
                isCastingMagic = false;
        }
    }

    private void OpenSpellWheel()
    {
        isSpellWheelOpen = true;
        radialSpellMenuUI.SetActive(true);

        UpdateSpellWheelCounts();

        // Default selection to slot 0 when opening
        selectedWheelSpellIndex = Mathf.Clamp(selectedWheelSpellIndex, 0, radialSpellMenuUI.transform.childCount - 1);
        HighlightSpellSlot(selectedWheelSpellIndex);

        // (Optional, but important if you use a locked FPS cursor)
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Prevent casting while wheel active
        isChargingSpell = false;
        isCastingMagic = false;
    }
    private void CloseSpellWheel()
    {
        isSpellWheelOpen = false;
        radialSpellMenuUI.SetActive(false);

        // Restore cursor state (if you’re using FPS-style look)
        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;

        spellToCast = spellInventory[selectedWheelSpellIndex];
        UpdateSpellUI();
    }

    private void UpdateSpellWheelSelection()
    {
        if (!isSpellWheelOpen || radialSpellMenuUI == null)
            return;

        // Center of screen (works well if your wheel is centered on screen)
        Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        Vector3 mousePos = Input.mousePosition;
        Vector2 delta = (Vector2)(mousePos - screenCenter);

        // Log always so we can see something in the console
        Debug.Log($"[Wheel] MousePos={mousePos}, Center={screenCenter}, Delta={delta}");

        // If the mouse is *exactly* at the center, do nothing
        if (delta.sqrMagnitude < 0.001f)
            return;

        // Angle with 0° at the top (12 o'clock), increasing clockwise
        // Atan2 normally has 0° at +X (right) CCW; we want 0° at +Y and clockwise
        float angleDeg = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
        if (angleDeg < 0f) angleDeg += 360f;

        int slotCount = Mathf.Min(radialSpellMenuUI.transform.childCount, spellInventory.Length);
        if (slotCount == 0) return;

        float sectorSize = 360f / slotCount;      // 45° for 8 spells
        int newIndex = Mathf.FloorToInt(angleDeg / sectorSize) % slotCount;

        Debug.Log($"[Wheel] Angle={angleDeg:F1}°, NewIndex={newIndex}");

        if (newIndex != selectedWheelSpellIndex)
        {
            selectedWheelSpellIndex = newIndex;
            HighlightSpellSlot(selectedWheelSpellIndex);
        }
    }

    private void HighlightSpellSlot(int index)
    {
        if (radialSpellMenuUI == null) return;

        int slotCount = radialSpellMenuUI.transform.childCount;

        for (int i = 0; i < slotCount; i++)
        {
            Transform slot = radialSpellMenuUI.transform.GetChild(i);
            Transform highlight = slot.Find("Highlight");

            bool shouldBeActive = (i == index);

            if (highlight != null)
            {
                highlight.gameObject.SetActive(shouldBeActive);
            }
        }
    }

    private void UpdateSpellWheelCounts()
    {
        for (int i = 0; i < radialSpellMenuUI.transform.childCount; i++)
        {
            Transform slot = radialSpellMenuUI.transform.GetChild(i);

            Spell spell = spellInventory[i];
            SpellName name = spell.SpellToCast.spellName;

            Transform countTextObj = slot.Find("Count");

            if (countTextObj != null)
            {
                Text countText = countTextObj.GetComponent<Text>();
                countText.text = spellCounts[name].ToString();
            }
        }
    }


    void CastSpell()
    {
        Debug.Log("Casting spell: " + spellToCast.SpellToCast.spellName);
        SpellName name = spellToCast.SpellToCast.spellName;
        SpellType type = spellToCast.SpellToCast.spellType;

        if (name == SpellName.MagicMissile)
        {
            if (magicMissileRoutine != null)
            {
                StopCoroutine(magicMissileRoutine);
            }
            magicMissileRoutine = StartCoroutine(CastMagicMissiles());
        }
        else if (type == SpellType.Buff)
        {
            Spell buffInstance = Instantiate(spellToCast, buffPoint.position, buffPoint.rotation);
            buffInstance.transform.SetParent(buffPoint, true); // keep current world pos

            switch (name)
            {
                case SpellName.Heal:
                    if (playerBaseStats != null)
                    {
                        playerBaseStats.HealPlayer(spellToCast.SpellToCast.Damage); // Using Damage field as heal amount
                    }
                    break;

                case SpellName.Haste:
                    if (hasteRoutine != null)
                        StopCoroutine(hasteRoutine);
                    hasteRoutine = StartCoroutine(ApplyHasteBuff(spellToCast.SpellToCast.BuffFactor, spellToCast.SpellToCast.SpeedFactor, spellToCast.SpellToCast.Lifetime));
                    break;

                case SpellName.Boost:
                    if (boostRoutine != null)
                        StopCoroutine(boostRoutine);
                    boostRoutine = StartCoroutine(ApplyBoostBuff(
                        spellToCast.SpellToCast.BuffFactor,      
                        spellToCast.SpellToCast.Lifetime
                    ));
                    break;
            }
            UpdateSpellUI();
        }
        else if (type == SpellType.Aerial)
        {
            if (!hasValidAoeTarget)
            {
                Debug.Log("No valid aerial target (too steep / no ground).");
                return;
            }
            Vector3 spawnPos = currentAoePosition;
            // If the indicator is still around, use its position to guarantee a match
            if (activeAoeIndicator != null)
            {
                spawnPos = activeAoeIndicator.transform.position;
                Debug.Log("Using AOE indicator position for spell spawn.");
            }

            Instantiate(spellToCast, spawnPos, Quaternion.identity);
            UpdateSpellUI();
        }
        else
        {
            Instantiate(spellToCast, castPoint.position, castPoint.rotation);
            UpdateSpellUI();
        }
    }

    private IEnumerator CastMagicMissiles()
    {
        int missileCount = 6;
        float delayBetweenShots = 0.5f * hasteFactor; // tweak this for pacing
        UpdateSpellUI();

        for (int i = 0; i < missileCount; i++)
        {
            //add slight spread
            Quaternion spread = Quaternion.Euler(0, UnityEngine.Random.Range(-5f, 5f), 0);
            Instantiate(spellToCast, castPoint.position, castPoint.rotation * spread);

            yield return new WaitForSeconds(delayBetweenShots);
        }

        magicMissileRoutine = null;
        isCastingMagic = false;
    }

    private IEnumerator ApplyHasteBuff(float buffFactor, float speedFactor, float duration)
    {
        hasteFactor = originalHasteFactor * buffFactor;
        playerMovement.speedFactor = playerMovement.originalSpeedFactor * speedFactor;
        playerMovement.RecalculateSpeed();

        yield return new WaitForSeconds(duration);

        // Restore original values
        hasteFactor = originalHasteFactor;
        playerMovement.speedFactor = playerMovement.originalSpeedFactor;
        playerMovement.RecalculateSpeed();
        hasteRoutine = null;
    }

    private IEnumerator ApplyBoostBuff(float damageFactor, float duration)
    {
        boostDamageFactor = originalBoostDamageFactor * damageFactor;

        yield return new WaitForSeconds(duration);
        boostDamageFactor = originalBoostDamageFactor;

        boostRoutine = null;
    }



    private bool IsSurfaceValid(Vector3 normal)
    {
        float angleFromUp = Vector3.Angle(normal, Vector3.up);
        return angleFromUp <= maxAllowedSlopeAngle;
    }

    private void UpdateAerialTargeting()
    {
        if (mainCamera == null || spellToCast == null || spellToCast.SpellToCast == null)
            return;

        float maxRange = spellToCast.SpellToCast.MaxRange;

        // 1) Ray from crosshair
        Ray ray = mainCamera.ScreenPointToRay(
            new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));

        Vector3 candidateHorizontalPos;
        RaycastHit hit;

        // Try to hit something with the camera ray
        if (Physics.Raycast(ray, out hit, maxAerialRayDistance, aerialGroundMask, QueryTriggerInteraction.Ignore))
        {
            // Use hit point but clamp distance from player
            Vector3 fromPlayer = hit.point - transform.position;
            if (fromPlayer.magnitude > maxRange)
                fromPlayer = fromPlayer.normalized * maxRange;

            candidateHorizontalPos = transform.position + fromPlayer;
        }
        else
        {
            // If nothing under crosshair, just use forward from player up to max range
            Vector3 flatForward = Vector3.ProjectOnPlane(mainCamera.transform.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = transform.forward;

            candidateHorizontalPos = transform.position + flatForward * maxRange;
        }

        // 2) Snap that horizontal position DOWN onto ground / top of box / ramp
        RaycastHit groundHit;
        Vector3 start = candidateHorizontalPos + Vector3.up * maxGroundCastHeight;
        if (!Physics.Raycast(start, Vector3.down, out groundHit, maxGroundCastDistance, aerialGroundMask, QueryTriggerInteraction.Ignore))
        {
            // No surface under candidate → no valid target
            hasValidAoeTarget = false;
            if (activeAoeIndicator != null)
                activeAoeIndicator.SetActive(false);
            return;
        }

        if (!IsSurfaceValid(groundHit.normal))
        {
            // Surface is too steep (e.g., wall) → don't allow casting here
            hasValidAoeTarget = false;
            if (activeAoeIndicator != null)
                activeAoeIndicator.SetActive(false);
            return;
        }

        hasValidAoeTarget = true;

        Vector3 finalPoint = groundHit.point;
        Vector3 finalNormal = groundHit.normal;

        currentAoePosition = finalPoint;

        // 3) Place the indicator

        GameObject prefab = spellToCast.SpellToCast.AoeIndicatorPrefab;
        if (prefab == null) return;

        // Slightly above the surface so it doesn't clip
        const float indicatorOffset = 0.01f;
        Vector3 indicatorPos = finalPoint + finalNormal * indicatorOffset;
        currentAoePosition = finalPoint;

        // Keep it mostly upright (allow tilt only for gentle slopes)
        float angleFromUp = Vector3.Angle(finalNormal, Vector3.up);
        Vector3 visualNormal = (angleFromUp > maxAllowedSlopeAngle) ? Vector3.up : finalNormal;

        Quaternion indicatorRot = Quaternion.FromToRotation(Vector3.up, visualNormal);

        if (activeAoeIndicator == null)
        {
            activeAoeIndicator = Instantiate(prefab, indicatorPos, indicatorRot);
        }
        else
        {
            activeAoeIndicator.SetActive(true);
            activeAoeIndicator.transform.SetPositionAndRotation(indicatorPos, indicatorRot);
        }
    }

    public void BuySpell(SpellName name, int amount)   
    {
        if (spellInventory.Any(s => s.SpellToCast.spellName == name))
        {
            spellCounts[name] += amount;
        }
        else
        {
            spellInventory = spellInventory.Append(
                spellsList.First(s => s.SpellToCast.spellName == name)
            ).ToArray();
            spellCounts[name] += amount;
        }
        
        if (spellToCast.SpellToCast.spellName == name)
        {
            UpdateSpellUI();
        }
    }


}
