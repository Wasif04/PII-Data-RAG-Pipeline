using UnityEngine;

public class EnemySpawner : MonoBehaviour
{

    [Header("Enemy Settings")]
    public GameObject[] enemyPrefabs;
    public float spawnDelay;
    private float nextSpawnTime = 0;
    private int curWave = 0;

    public bool isActive;

    [Header("Visual Indicator")]
    public Material activeMaterial;
    public Material inactiveMaterial;
    private Renderer spawnerRenderer;

    void Start()
    {
        isActive = false;
        spawnerRenderer = GetComponent<Renderer>();
        UpdateSpawnerMaterial();
    }

    // Update is called once per frame
    void Update()
    {
        if (Time.time >= nextSpawnTime)
        {
            SpawnEnemy();
            nextSpawnTime = Time.time + Random.Range(spawnDelay - 1f, spawnDelay + 1f);
        }

        if (curWave == 0) { isActive = false; }

        UpdateSpawnerMaterial();
    }

    void SpawnEnemy()
    {
        if (isActive && curWave > 0)
        {
            Vector3 randomOffset = new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            Instantiate(enemyPrefabs[Random.Range(0, enemyPrefabs.Length)],
                        transform.position + randomOffset,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            curWave -= 1;
        }
    }

    public void setIsActive(bool active) { isActive = active; }
    public void setCurWave(int num) { curWave = num; }

    private void UpdateSpawnerMaterial()
    {
        if (spawnerRenderer != null)
        {
            spawnerRenderer.material = isActive ? activeMaterial : inactiveMaterial;
        }
    }
}
