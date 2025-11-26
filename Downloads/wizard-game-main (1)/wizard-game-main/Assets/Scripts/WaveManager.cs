using TMPro;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public EnemySpawner[] spawners;
    public bool isWaveOngoing;
    private int numEnemiesPerWave = 5;
    public TextMeshProUGUI startWaveText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        isWaveOngoing = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F) && !isWaveOngoing)
        {
            StartWave();
        }

        if (startWaveText)
        {
            startWaveText.gameObject.SetActive(!isWaveOngoing);
        }

        // check if the wave is still ongoing
        if (isWaveOngoing)
        {
            bool allSpawnersInactive = true;
            foreach (var spawner in spawners)
            {
                if (spawner.isActive)
                {
                    allSpawnersInactive = false;
                    break;
                }
            }
            if (allSpawnersInactive)
            {
                isWaveOngoing = false;
                numEnemiesPerWave++;
            }
        }
    }

    void StartWave()
    {
        isWaveOngoing = true;

        //start spawning mobs
        foreach (var spawner in spawners)
        {
            spawner.setCurWave(numEnemiesPerWave);
            spawner.isActive = true;
        }
    }
}
