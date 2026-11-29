using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CutsceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ScreenFader fader;
    [SerializeField] private ScrollLoop scroller;
    [SerializeField] private Transform player;
    [SerializeField] private Animator playerAnimator;   // ใช้ _PlayerAnim (พารามิเตอร์ isWalking)
    [SerializeField] private Transform enemy;           // วางไว้ขวานอกจอ (ไม่ต้องมี Enemy/EnemyMove)
    [SerializeField] private GameObject speechBubble;   // ลูกของ player: bubble + ข้อความ
    [SerializeField] private TMP_Text speechText;
    [SerializeField] private GameObject exclamationMark; // ลูกของ player: "!" เหนือหัว

    [Header("Dialogue")]
    [TextArea(1, 3)]
    [SerializeField] private string grumbleLine = "ทำไมวันนี้มันเงียบแบบนี้นะ...";
    [SerializeField] private float typingSpeed = 0.05f;
    [SerializeField] private float dialogueHoldTime = 2f;

    [Header("Timing (วินาที)")]
    [SerializeField] private float startBlackHold = 0.5f;
    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float walkBeforeDialogue = 2.5f;
    [SerializeField] private float walkAfterDialogue = 1.5f;
    [SerializeField] private float alertHoldTime = 1.5f;
    [SerializeField] private float fadeOutDuration = 1.2f;
    [SerializeField] private float blackHoldBeforeLoad = 0.6f;

    [Header("Enemy encounter")]
    [Tooltip("ระยะห่างแนวนอน (หน่วยโลก) ที่ผู้เล่นหยุดเมื่อเจอศัตรู")]
    [SerializeField] private float stopDistance = 3f;
    [Tooltip("กันค้าง: ถ้าศัตรูยังไม่ถึงระยะภายในเวลานี้ ให้หยุดเลย")]
    [SerializeField] private float encounterTimeout = 10f;

    [Header("Next scene")]
    [SerializeField] private string nextSceneName = "Level1";

    private bool isEnding;

    private void Start()
    {
        if (speechBubble != null) speechBubble.SetActive(false);
        if (exclamationMark != null) exclamationMark.SetActive(false);

        SetWalking(true);
        StartCoroutine(MainSequence());
    }

    private void Update()
    {
        if (isEnding || Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame
            || Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StopAllCoroutines();
            StartCoroutine(EndRoutine());
        }
    }

    private IEnumerator MainSequence()
    {
        // 1) จอดำ → fade เผยฉาก
        yield return new WaitForSeconds(startBlackHold);
        yield return fader.FadeTo(0f, fadeInDuration);

        // 2) เดินไปสักพัก แล้วบ่น
        yield return new WaitForSeconds(walkBeforeDialogue);
        yield return ShowDialogue();
        yield return new WaitForSeconds(walkAfterDialogue);

        // 3) ศัตรูเลื่อนเข้ามาพร้อมฉากจนถึงระยะหยุด
        float elapsed = 0f;
        while (enemy != null
               && enemy.position.x - player.position.x > stopDistance
               && elapsed < encounterTimeout)
        {
            enemy.position += Vector3.left * scroller.CurrentSpeed * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }

        // หยุด: ฉากหยุดเลื่อน ตัวละครเป็น idle แล้วขึ้นเครื่องหมายตกใจ
        scroller.SetScrolling(false);
        SetWalking(false);
        yield return ShowAlert();
        yield return new WaitForSeconds(alertHoldTime);

        // 4) จอมืด → เริ่มเกม
        yield return EndRoutine();
    }

    private IEnumerator ShowDialogue()
    {
        if (speechBubble == null || speechText == null) yield break;

        speechBubble.SetActive(true);
        speechText.text = "";

        foreach (char c in grumbleLine)
        {
            speechText.text += c;
            if (!char.IsWhiteSpace(c)) AudioManager.PlayTextBlip();
            yield return new WaitForSeconds(Mathf.Max(0f, typingSpeed));
        }

        yield return new WaitForSeconds(dialogueHoldTime);

        speechBubble.SetActive(false);
    }

    private IEnumerator ShowAlert()
    {
        if (exclamationMark == null) yield break;

        exclamationMark.SetActive(true);

        // เด้งเล็กน้อยตอนปรากฏ
        Transform t = exclamationMark.transform;
        Vector3 finalScale = t.localScale;
        float duration = 0.2f;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / duration);
            t.localScale = finalScale * Mathf.Lerp(0.2f, 1.2f, k);
            yield return null;
        }
        t.localScale = finalScale;
    }

    private IEnumerator EndRoutine()
    {
        isEnding = true;

        yield return fader.FadeTo(1f, fadeOutDuration);
        yield return new WaitForSeconds(blackHoldBeforeLoad);

        SceneManager.LoadScene(nextSceneName);
    }

    private void SetWalking(bool walking)
    {
        if (playerAnimator != null)
        {
            playerAnimator.SetBool("isWalking", walking);
        }

        AudioManager.SetWalking(walking);
    }
}