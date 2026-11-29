using UnityEngine;
using UnityEngine.SceneManagement;

public class UI_script : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string cutsceneSceneName_ = "Cutscene1";

    [Header("Title")]
    public GameObject tutorialPanel;
    public GameObject creditsPanel;

    public void OnClickStart()
    {
        AudioManager.PlayClick();
        SceneManager.LoadScene(cutsceneSceneName_);
    }

    public void OnClickTutorial()
    {
        AudioManager.PlayClick();
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
    }

    public void OnClickCredits()
    {
        AudioManager.PlayClick();
        if (creditsPanel != null) creditsPanel.SetActive(true);
    }

    public void OnClickClosePanels()
    {
        AudioManager.PlayClick();
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }
}