using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Cutscene2Controller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ScreenFader fader;
    [Tooltip("ตัวละคร NPC (อันที่เห็นตอนเริ่ม) — ใส่ object ที่มี Animator ของ NPC1")]
    [SerializeField] private GameObject npc;
    [Tooltip("ตัว Player จริง วางตำแหน่งเดียวกับ NPC สคริปต์จะซ่อนไว้ตอนเริ่ม")]
    [SerializeField] private GameObject player;
    [SerializeField] private Transform dog;
    [SerializeField] private GameObject speechBubble;   // ลูกของ NPC ได้ (จะถูกซ่อนก่อนกลายร่าง)
    [SerializeField] private TMP_Text speechText;
    [SerializeField] private GameObject exclamationMark; // สคริปต์จะย้ายไปเป็นลูกของ Player ให้เอง

    [Header("Monologue (NPC พูดกับตัวเอง)")]
    [TextArea(1, 3)]
    [SerializeField] private string[] monologueLines =
    {
        "...Maybe I should have said something.",
        "Nobody's listening anyway.",
        "Then again... maybe I'm not who I thought I was."
    };
    [SerializeField] private float typingSpeed = 0.05f;
    [SerializeField] private float lineHoldTime = 1.3f;

    [Header("Transformation")]
    [Tooltip("จำนวนครั้งที่กะพริบสลับ NPC/Player (ใส่เลขคู่)")]
    [SerializeField] private int flashCount = 8;
    [SerializeField] private float flashInterval = 0.07f;
    [SerializeField] private float popDuration = 0.3f;

    [Header("Dog")]
    [SerializeField] private float dogSpeed = 12f;
    [Tooltip("หมาหยุดเมื่อห่างจาก Player แค่นี้ (หน่วยโลก)")]
    [SerializeField] private float dogStopDistance = 3f;
    [SerializeField] private float dogBobHeight = 0.15f;
    [SerializeField] private float dogBobSpeed = 14f;
    [Tooltip("ติ๊กถ้าสไปรต์หมาหันขวา (สคริปต์จะ flip ให้หันซ้ายตอนวิ่งเข้ามา)")]
    [SerializeField] private bool dogSpriteFacesRight = false;
    [SerializeField] private float dogTimeout = 8f;
    [Tooltip("ให้ตัวที่วิ่งเข้ามาส่งเสียงเห่าตอนเข้าฉาก (Cutscene2 = หมา ติ๊ก / Cutscene3 = โจร เอาติ๊กออก)")]
    [SerializeField] private bool dogBarks = true;

    [Header("Timing (วินาที)")]
    [SerializeField] private float startBlackHold = 0.5f;
    [SerializeField] private float fadeInDuration = 1.5f;
    [SerializeField] private float beforeMonologue = 1.2f;
    [SerializeField] private float afterMonologue = 0.8f;
    [SerializeField] private float afterTransform = 1.2f;
    [SerializeField] private float alertHoldTime = 1.5f;
    [SerializeField] private float fadeOutDuration = 1.2f;
    [SerializeField] private float blackHoldBeforeLoad = 0.6f;

    [Header("Next scene")]
    [SerializeField] private string nextSceneName = "Level2";

    private bool isEnding;

    private void Start()
    {
        if (speechBubble != null) speechBubble.SetActive(false);

        if (exclamationMark != null)
        {
            // ย้ายไปเป็นลูกของ Player (คงตำแหน่ง/ขนาดในโลกไว้) เพราะ NPC จะถูกซ่อนตอนกลายร่าง
            if (player != null) exclamationMark.transform.SetParent(player.transform, true);
            exclamationMark.SetActive(false);
        }

        if (npc != null) npc.SetActive(true);
        if (player != null) player.SetActive(false);

        if (dog != null && dogSpriteFacesRight && dog.TryGetComponent(out SpriteRenderer dogSr))
        {
            dogSr.flipX = true;
        }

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
        // 1) เผยฉาก
        yield return new WaitForSeconds(startBlackHold);
        yield return fader.FadeTo(0f, fadeInDuration);

        // 2) NPC พูดกับตัวเอง
        yield return new WaitForSeconds(beforeMonologue);
        yield return Monologue();
        yield return new WaitForSeconds(afterMonologue);

        // 3) กลายร่างเป็น Player
        yield return TransformIntoPlayer();
        yield return new WaitForSeconds(afterTransform);

        // 4) หมาวิ่งเข้ามา → ตกใจ
        yield return DogRunsIn();
        yield return ShowAlert();
        yield return new WaitForSeconds(alertHoldTime);

        // 5) ตัดเข้า Level2
        yield return EndRoutine();
    }

    private IEnumerator Monologue()
    {
        if (speechBubble == null || speechText == null) yield break;

        speechBubble.SetActive(true);

        foreach (string line in monologueLines)
        {
            speechText.text = "";
            foreach (char c in line)
            {
                speechText.text += c;
                if (!char.IsWhiteSpace(c)) AudioManager.PlayTextBlip();
                yield return new WaitForSeconds(Mathf.Max(0f, typingSpeed));
            }
            yield return new WaitForSeconds(lineHoldTime);
        }

        speechBubble.SetActive(false);
    }

    private IEnumerator TransformIntoPlayer()
    {
        if (npc == null || player == null) yield break;

        // กะพริบสลับ NPC ↔ Player
        for (int i = 0; i < flashCount; i++)
        {
            bool showPlayer = i % 2 == 1;
            npc.SetActive(!showPlayer);
            player.SetActive(showPlayer);
            yield return new WaitForSeconds(Mathf.Max(0.01f, flashInterval));
        }

        // จบที่ Player แล้วเด้งขนาดเล็กน้อย
        npc.SetActive(false);
        player.SetActive(true);

        Transform t = player.transform;
        Vector3 baseScale = t.localScale;
        float time = 0f;
        while (time < popDuration)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / popDuration);
            t.localScale = baseScale * Mathf.Lerp(0.6f, 1f, EaseOutBack(k));
            yield return null;
        }
        t.localScale = baseScale;
    }

    private IEnumerator DogRunsIn()
    {
        if (dog == null || player == null) yield break;

        if (dogBarks) AudioManager.PlayBark();

        float baseY = dog.position.y;
        float time = 0f;

        while (dog.position.x - player.transform.position.x > dogStopDistance && time < dogTimeout)
        {
            time += Time.deltaTime;

            Vector3 p = dog.position;
            p.x -= dogSpeed * Time.deltaTime;
            p.y = baseY + Mathf.Abs(Mathf.Sin(time * dogBobSpeed)) * dogBobHeight; // วิ่งเด้งๆ
            dog.position = p;

            yield return null;
        }

        Vector3 end = dog.position;
        end.y = baseY;
        dog.position = end;
    }

    private IEnumerator ShowAlert()
    {
        if (exclamationMark == null) yield break;

        exclamationMark.SetActive(true);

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

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}