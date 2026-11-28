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
        SceneManager.LoadScene(cutsceneSceneName_);
    }

    public void OnClickTutorial()
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
    }

    public void OnClickCredits()
    {
        if (creditsPanel != null) creditsPanel.SetActive(true);
    }

    public void OnClickClosePanels()
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }
}