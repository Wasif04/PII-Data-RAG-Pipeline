using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStarter : MonoBehaviour
{
    public string gameplaySceneName = "SampleScene"; // Replace with your real scene name

    public void StartGame()
    {
        // Load the main game scene
        SceneManager.LoadScene(gameplaySceneName);
        Time.timeScale = 1f; // Reset in case the game was paused
    }
}
