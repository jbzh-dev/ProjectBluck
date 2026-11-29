using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

    [Header("Thanks for playing")]
    [SerializeField] private string thanksMessage = "Thanks for playing";
    [SerializeField] private float thanksFontSize = 72f;
    [SerializeField] private Color thanksColor = Color.white;
    [SerializeField] private float thanksFadeIn = 1.5f;
    [SerializeField] private float thanksHold = 3f;
    [SerializeField] private float thanksFadeOut = 1.2f;
    [Tooltip("จอดำค้างหลังข้อความหายไป ก่อนตัดเข้า Title")]
    [SerializeField] private float blackHoldAfterThanks = 0.8f;

    [Header("After")]
    [Tooltip("หลัง Thanks for playing แล้วไปซีนนี้")]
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

        yield return ShowThanks();

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    /// <summary>ขึ้นข้อความ Thanks for playing บนจอดำ (สร้าง UI เองตอนรัน) แล้วค่อยๆ จางหาย</summary>
    private IEnumerator ShowThanks()
    {
        if (string.IsNullOrEmpty(thanksMessage)) yield break;

        GameObject canvasGo = new GameObject("ThanksCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // อยู่เหนือ FadeCanvas
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject textGo = new GameObject("ThanksText");
        textGo.transform.SetParent(canvasGo.transform, false);
        TextMeshProUGUI label = textGo.AddComponent<TextMeshProUGUI>();
        label.text = thanksMessage;
        label.fontSize = thanksFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        yield return FadeLabel(label, 0f, 1f, thanksFadeIn);
        yield return new WaitForSecondsRealtime(thanksHold);
        yield return FadeLabel(label, 1f, 0f, thanksFadeOut);
        yield return new WaitForSecondsRealtime(blackHoldAfterThanks);

        Destroy(canvasGo);
    }

    private IEnumerator FadeLabel(TMP_Text label, float from, float to, float duration)
    {
        Color c = thanksColor;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)) * thanksColor.a;
            label.color = c;
            yield return null;
        }
        c.a = to * thanksColor.a;
        label.color = c;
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

            int idx = visible - 1;
            TMP_TextInfo info = dialogueText.textInfo;
            if (idx < info.characterCount && !char.IsWhiteSpace(info.characterInfo[idx].character))
            {
                AudioManager.PlayTextBlip();
            }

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