using UnityEngine;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Player Currency")]
    public int coins = 50; // starting coins

    [Header("Spell Costs")]
    private int fireballCost = 10;
    private int iceBoltCost = 15;

    [Header("UI References")]
    public TextMeshProUGUI coinText;
    public TextMeshProUGUI fireballText;
    public TextMeshProUGUI iceBoltText;

    [Header("Player Reference")]
    public PlayerMagicSystem playerMagicSystem;

    private void Start()
    {
        UpdateUI();
    }

    // Called when the "Buy Fireball" button is clicked
    public void BuyFireball()
    {
        TryPurchase(SpellName.Fireball, fireballCost);
    }

    // Called when the "Buy Ice Bolt" button is clicked
    public void BuyIceBolt()
    {
        TryPurchase(SpellName.IceBolt, iceBoltCost);
    }

    private void TryPurchase(SpellName type, int cost)
    {
        if (coins >= cost)
        {
            coins -= cost;

            // Tell the player's magic system to add 1 spell
            playerMagicSystem.BuySpell(type, 1);

            UpdateUI();
        }
        else
        {
            Debug.Log("❌ Not enough coins to buy " + type);
        }
    }

    private void UpdateUI()
    {
        coinText.text = $"Coins: {coins}";
        fireballText.text = $"Fireball: {playerMagicSystem.spellCounts[SpellName.Fireball]}";
        iceBoltText.text = $"Ice Bolt: {playerMagicSystem.spellCounts[SpellName.IceBolt]}";
    }
}
