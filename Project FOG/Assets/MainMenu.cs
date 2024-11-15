using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void OnStart()
    {
        SceneManager.LoadScene("MainGame");
    }

    public void OnQuit()
    {
        Debug.Log("Quit");
        Application.Quit();
    }
}
