using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class PlayerBaseStats : MonoBehaviour
{
    public float gold = 100;
    public float maxHealth = 100;
    public float health = 100;
    public Text HealthNumber;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Coin"))
        {
            gold += 10;
            Debug.Log("Picked up gold! Total: " + gold);
            Destroy(other.gameObject);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    void Awake()
    {
        updateHealthUI();
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void HealPlayer(float amount)
    {
        health += amount;
        if (health > 100) health = 100;
        Debug.Log("Healed! Current health: " + health);
        updateHealthUI();
    }

    void updateHealthUI()
    {
        HealthNumber.text = health.ToString("F0") + " / " + maxHealth.ToString("F0");

        float t = health / maxHealth;   
        Color newColor;
        if (t > 0.5f)
        {
            float lerp = (t - 0.5f) * 2f; 
            newColor = Color.Lerp(Color.yellow, Color.green, lerp);
        }
        else
        {
            float lerp = t * 2f;
            newColor = Color.Lerp(Color.red, Color.yellow, lerp);
        }

        HealthNumber.color = newColor;
    }

}
