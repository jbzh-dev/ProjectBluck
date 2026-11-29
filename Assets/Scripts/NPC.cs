using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public interface IInteractable
{
    void Interact();
}

public class NPC : MonoBehaviour, IInteractable
{
    public NPCDialogue dialogueData;
    public GameObject dialoguePanel;
    public TMP_Text dialogueText, nameText;
    [SerializeField] private float interactionRange = 1.5f;

    [Header("After dialogue")]
    [Tooltip("คุยจบแล้วโหลดซีนนี้ (ปล่อยว่าง = ไม่ไปไหน)")]
    [SerializeField] private string nextSceneName = "Level2";
    [SerializeField] private float fadeOutDuration = 1f;
    [SerializeField] private float blackHoldBeforeLoad = 0.3f;

    private int dialogueIndex;
    private bool isTyping, isDialogueActive, isLoadingNext;
    private float previousTimeScale = 1f;
    private Transform playerTransform;
    private Coroutine typingRoutine;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("NPC could not find an object tagged Player.", this);
            return;
        }

        playerTransform = player.transform;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && CanInteract())
        {
            Interact();
        }
    }

    public bool CanInteract()
    {
        if (isLoadingNext) return false;
        return isDialogueActive || (Time.timeScale > 0f && IsPlayerInRange());
    }

    public void Interact()
    {
        if (!CanInteract())
        {
            return;
        }

        if (dialogueData == null)
        {
            Debug.LogError("NPC requires dialogue data.", this);
            return;
        }

        if (!isDialogueActive)
        {
            StartDialogue();
        }
        else
        {
            NextLine();
        }
    }

    private void StartDialogue()
    {
        if (dialoguePanel == null || dialogueText == null || nameText == null)
        {
            Debug.LogError("NPC dialogue panel, text, and name references must be assigned.", this);
            return;
        }

        if (dialogueData.LineCount == 0)
        {
            Debug.LogWarning("NPC dialogue data contains no dialogue lines.", this);
            return;
        }

        isDialogueActive = true;
        dialogueIndex = 0;

        dialoguePanel.SetActive(true);
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        ShowLine();
    }

    private void ShowLine()
    {
        if (!dialogueData.TryGetLine(dialogueIndex, out string speakerName, out Color color,
                                     out string text, out bool autoProgress))
        {
            EndDialogue();
            return;
        }

        // ชื่อและข้อความเปลี่ยนตามคนพูด
        nameText.text = speakerName;
        nameText.color = color;
        dialogueText.color = color;

        typingRoutine = StartCoroutine(TypeLine(text, autoProgress));
    }

    private void NextLine()
    {
        if (isTyping)
        {
            // กดข้ามการพิมพ์ → โชว์ทั้งบรรทัดทันที
            if (typingRoutine != null) StopCoroutine(typingRoutine);
            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            return;
        }

        dialogueIndex++;
        if (dialogueIndex < dialogueData.LineCount)
        {
            ShowLine();
        }
        else
        {
            EndDialogue();
        }
    }

    private IEnumerator TypeLine(string text, bool autoProgress)
    {
        isTyping = true;

        dialogueText.text = text;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;

        for (int visible = 1; visible <= total; visible++)
        {
            dialogueText.maxVisibleCharacters = visible;
            PlayBlip(visible);
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, dialogueData.typingSpeed));
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;

        if (autoProgress)
        {
            int currentLine = dialogueIndex;
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, dialogueData.autoProgressDelay));
            if (isDialogueActive && !isTyping && dialogueIndex == currentLine)
            {
                NextLine();
            }
        }
    }

    private void PlayBlip(int visibleCount)
    {
        int i = visibleCount - 1;
        TMP_TextInfo info = dialogueText.textInfo;
        if (i >= 0 && i < info.characterCount && !char.IsWhiteSpace(info.characterInfo[i].character))
        {
            AudioManager.PlayTextBlip();
        }
    }

    public void EndDialogue()
    {
        if (!isDialogueActive) return;

        CloseDialogueUI();

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            // คุยจบ → fade ดำ แล้วไปด่านถัดไป (timeScale ยังเป็น 0 ระหว่าง fade ผู้เล่นจะไม่ขยับ)
            isLoadingNext = true;
            StartCoroutine(LoadNextSceneRoutine());
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }
    }

    private void CloseDialogueUI()
    {
        StopAllCoroutines();
        isDialogueActive = false;
        isTyping = false;

        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private IEnumerator LoadNextSceneRoutine()
    {
        ScreenFader fader = FindFirstObjectByType<ScreenFader>();
        if (fader != null)
        {
            yield return fader.FadeTo(1f, fadeOutDuration);
        }

        yield return new WaitForSecondsRealtime(blackHoldBeforeLoad);

        Time.timeScale = 1f; // กัน timeScale ค้างเป็น 0 ในซีนถัดไป
        SceneManager.LoadScene(nextSceneName);
    }

    private bool IsPlayerInRange()
    {
        return playerTransform != null
            && Vector2.Distance(transform.position, playerTransform.position) <= interactionRange;
    }

    private void OnDisable()
    {
        if (isDialogueActive)
        {
            CloseDialogueUI();
            Time.timeScale = previousTimeScale;
        }
    }
}