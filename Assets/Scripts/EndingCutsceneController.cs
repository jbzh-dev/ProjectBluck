using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// ฉากจบ: main คุยกับ Lady ด้วย UI dialogue แบบเดียวกับใน Level (กรอบดำ + ชื่อคนพูด)
/// ชื่อ/สีเปลี่ยนตามคนพูดจาก NPCDialogue (speakers + lines)
/// ลำดับ: fade-in → รอสักครู่ → dialogue (คลิก/E/Space/Enter = ข้ามการพิมพ์/ไปบรรทัดถัดไป)
///        → fade-out → โหลด nextSceneName
/// </summary>
public class EndingCutsceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ScreenFader fader;
    [Tooltip("UI Dialogue Panel (DisloguePanel ใน prefab UI)")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text nameText;
    [Tooltip("NPCDialogue ของฉากจบ: speakerIndex 0 = main, 1 = Lady (หรือแล้วแต่ตั้ง)")]
    [SerializeField] private NPCDialogue dialogue;

    [Header("Characters (ไม่ใส่ก็ได้)")]
    [Tooltip("ล็อกไม่ให้ผู้เล่นเดินระหว่างฉาก")]
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform lady;
    [Tooltip("หันหน้าเข้าหากันตอนเริ่มฉาก")]
    [SerializeField] private bool faceEachOther = true;
    [Tooltip("ภาพผู้เล่นต้นฉบับหันขวา (ปกติใช่)")]
    [SerializeField] private bool playerSpriteFacesRight = true;
    [Tooltip("ภาพ Lady ต้นฉบับหันขวา")]
    [SerializeField] private bool ladySpriteFacesRight = false;

    [Header("Timing")]
    [SerializeField] private float startBlackHold = 0.5f;
    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float beforeDialogue = 1f;
    [SerializeField] private float afterDialogue = 0.8f;
    [SerializeField] private float fadeOutDuration = 1.5f;
    [SerializeField] private float blackHoldBeforeLoad = 1f;

    [Header("After")]
    [Tooltip("จบฉากแล้วไปซีนนี้ (เช่น Title หรือซีนเครดิต)")]
    [SerializeField] private string nextSceneName = "Title";

    private bool skipPressed;

    private void Start()
    {
        // กัน NPC เดิมบน Lady (ถ้ายังติดมา) เริ่มคุยเองตอนกด E
        if (lady != null && lady.TryGetComponent(out NPC oldNpc)) oldNpc.enabled = false;

        if (player != null) player.MovementLocked = true;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        if (faceEachOther) FaceEachOther();

        StartCoroutine(MainSequence());
    }

    private void Update()
    {
        // จับการกดไว้เป็น flag (coroutine ตรวจแล้วล้างเอง)
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool key = Keyboard.current != null &&
                   (Keyboard.current.eKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame);
        if (click || key) skipPressed = true;
    }

    private IEnumerator MainSequence()
    {
        yield return new WaitForSecondsRealtime(startBlackHold);
        if (fader != null) yield return fader.FadeTo(0f, fadeInDuration);
        yield return new WaitForSecondsRealtime(beforeDialogue);

        yield return PlayDialogue();

        yield return new WaitForSecondsRealtime(afterDialogue);
        if (fader != null) yield return fader.FadeTo(1f, fadeOutDuration);
        yield return new WaitForSecondsRealtime(blackHoldBeforeLoad);

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    private IEnumerator PlayDialogue()
    {
        if (dialogue == null || dialoguePanel == null || dialogueText == null || nameText == null)
        {
            Debug.LogError("EndingCutsceneController: dialogue / panel / text / name ยังไม่ได้ใส่ใน Inspector", this);
            yield break;
        }

        dialoguePanel.SetActive(true);

        for (int i = 0; i < dialogue.LineCount; i++)
        {
            if (!dialogue.TryGetLine(i, out string speaker, out Color color, out string text, out bool autoProgress))
                break;

            // ชื่อและข้อความเปลี่ยนตามคนพูด
            nameText.text = speaker;
            nameText.color = color;
            dialogueText.color = color;

            yield return TypeLine(text);

            if (autoProgress)
            {
                yield return new WaitForSecondsRealtime(Mathf.Max(0f, dialogue.autoProgressDelay));
            }
            else
            {
                skipPressed = false;
                yield return new WaitUntil(() => skipPressed); // รอผู้เล่นกดไปบรรทัดถัดไป
            }
        }

        dialogueText.text = "";
        nameText.text = "";
        dialoguePanel.SetActive(false);
    }

    private IEnumerator TypeLine(string text)
    {
        dialogueText.text = text;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;

        skipPressed = false;
        for (int visible = 1; visible <= total; visible++)
        {
            if (skipPressed) break; // กดข้ามการพิมพ์ → โชว์ทั้งบรรทัด
            dialogueText.maxVisibleCharacters = visible;
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, dialogue.typingSpeed));
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;
        skipPressed = false;
    }

    private void FaceEachOther()
    {
        if (player == null || lady == null) return;

        bool ladyIsRight = lady.position.x > player.transform.position.x;

        // ผู้เล่นหันไปหา Lady
        SpriteRenderer pSr = player.GetComponentInChildren<SpriteRenderer>();
        if (pSr != null) pSr.flipX = playerSpriteFacesRight ? !ladyIsRight : ladyIsRight;

        // Lady หันกลับมาหาผู้เล่น
        SpriteRenderer lSr = lady.GetComponentInChildren<SpriteRenderer>();
        if (lSr != null) lSr.flipX = ladySpriteFacesRight ? ladyIsRight : !ladyIsRight;
    }
}