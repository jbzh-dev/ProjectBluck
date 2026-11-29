using UnityEngine;
using UnityEngine.SceneManagement;

public class Scene_gameover : MonoBehaviour
{
    public string Scene_title = "Title";

    void Start()
    {
        Time.timeScale = 1f;
    }

    public void OnClickRetry()
    {
        AudioManager.PlayClick();
        SceneManager.LoadScene(GameState.lastScene);
    }

    public void OnClickBackToTitle()
    {
        AudioManager.PlayClick();
        SceneManager.LoadScene(Scene_title);
    }
}