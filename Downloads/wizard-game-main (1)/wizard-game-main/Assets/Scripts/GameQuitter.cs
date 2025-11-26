using UnityEngine;

public class GameQuitter : MonoBehaviour
{
    public void QuitGame()
    {
        Debug.Log("Quit Game Pressed!");
        Application.Quit();
    }
}
