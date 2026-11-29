using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>ศัตรูที่ผู้เล่นเตะได้ (DogAI ใช้ตัวนี้)</summary>
public interface IKickable
{
    /// <summary>ตำแหน่งตัว (pivot) ในโลก</summary>
    Vector2 KickPosition { get; }

    /// <summary>ความ "หนา" ของตัว ใช้ขยายกล่องโจมตีให้ครอบถึงขอบตัว</summary>
    float KickRadius { get; }

    bool CanBeKicked { get; }

    void Kick(Vector2 kickerPosition);
}

/// <summary>รายชื่อศัตรูที่เตะได้ทั้งหมดในซีน (ศัตรูลงทะเบียนเอง) — ตรวจโดนด้วยตำแหน่งตรงๆ ไม่พึ่ง Physics2D</summary>
public static class KickableRegistry
{
    public static readonly List<IKickable> All = new List<IKickable>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        All.Clear();
    }

    public static void Register(IKickable k)
    {
        if (!All.Contains(k)) All.Add(k);
    }

    public static void Unregister(IKickable k)
    {
        All.Remove(k);
    }
}

/// <summary>
/// วางบน Player prefab คลิกซ้ายเพื่อโจมตี:
///  1) หันหน้าไปหาศัตรูที่ใกล้ที่สุดโดยอัตโนมัติ (ถ้าเปิด autoFaceNearestEnemy)
///  2) เล่น animation (trigger "attack")
///  3) กล่องโจมตีด้านหน้า "ออกฤทธิ์ต่อเนื่อง" hitActiveTime วินาที ตรวจทุกเฟรม ศัตรูตัวไหนเข้ากล่องก็โดนเตะ
/// ใช้ได้เฉพาะซีนใน enabledScenes (ปล่อยว่าง = ทุกซีน)
/// ตอนเข้าซีนจะมี hint ลอยเหนือหัว ("Left click to attack") จนกว่าจะคลิกครั้งแรก
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    [Header("References (ปล่อยว่างได้ จะหาเอง)")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Attack")]
    [SerializeField] private string attackTrigger = "attack";
    [SerializeField] private float attackCooldown = 0.45f;

    [Header("กล่องโจมตี (เลือก Player ดูกรอบแดงใน Scene view)")]
    [Tooltip("รอกี่วินาทีหลังคลิก กล่องถึงเริ่มทำงาน (ให้ตรงกับจังหวะเท้าเตะ)")]
    [SerializeField] private float hitStartDelay = 0.05f;
    [Tooltip("กล่องค้างทำงานนานเท่านี้ ศัตรูที่วิ่งเข้ามาระหว่างนี้โดนหมด")]
    [SerializeField] private float hitActiveTime = 0.3f;
    [Tooltip("ความยาวกล่องไปด้านหน้า (หน่วยโลก)")]
    [SerializeField] private float hitForward = 3.5f;
    [Tooltip("ความยาวกล่องไปด้านหลัง")]
    [SerializeField] private float hitBackward = 1f;
    [Tooltip("ครึ่งความสูงกล่อง (ขึ้น/ลงจากจุดกลางตัว)")]
    [SerializeField] private float hitHalfHeight = 1.8f;

    [Header("ช่วยเล็ง")]
    [Tooltip("ตอนคลิก หันไปหาศัตรูที่ใกล้ที่สุดอัตโนมัติ")]
    [SerializeField] private bool autoFaceNearestEnemy = true;
    [SerializeField] private float assistRange = 6f;

    [Header("Scenes")]
    [Tooltip("ซีนที่ใช้โจมตีได้ ปล่อยว่าง = ทุกซีน")]
    [SerializeField] private string[] enabledScenes = { "Level2" };

    [Header("Hint เหนือหัว")]
    [SerializeField] private bool showHint = true;
    [SerializeField] private string hintText = "Left click to attack";
    [Tooltip("รอกี่วินาทีหลังเข้าซีนก่อนแสดง (ให้จอสว่างก่อน)")]
    [SerializeField] private float hintStartDelay = 1.5f;
    [Tooltip("แสดงนานสุดกี่วินาที (ถ้ายังไม่คลิก) คลิกครั้งแรกแล้วจะหายเอง")]
    [SerializeField] private float hintDuration = 8f;
    [Tooltip("ความสูงเหนือจุดกลางตัวละคร (หน่วยโลก ไม่ถูกย่อตาม scale ของ Player)")]
    [SerializeField] private float hintHeight = 2.2f;
    [SerializeField] private float hintFontSize = 3f;

    private float nextAttackTime;
    private float swingEndTime;
    private float swingFacingSign = 1f;
    private bool allowedInThisScene;
    private bool hasTrigger;
    private bool hasAttacked;

    /// <summary>true ระหว่างที่กำลังเตะ (ตั้งแต่คลิกจนกล่องหมดเวลา) DogAI ใช้ตัดสินว่า "เตะชนะกัด"</summary>
    public bool IsAttackActive => Time.time < swingEndTime;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        allowedInThisScene = IsSceneAllowed();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == attackTrigger && p.type == AnimatorControllerParameterType.Trigger)
                {
                    hasTrigger = true;
                    break;
                }
            }

            if (!hasTrigger && allowedInThisScene)
            {
                Debug.LogWarning($"PlayerAttack: Animator ไม่มี Trigger ชื่อ \"{attackTrigger}\" " +
                                 "(ยังโจมตีได้ แต่จะไม่เล่น animation)", this);
            }
        }
    }

    private void Start()
    {
        if (showHint && allowedInThisScene)
        {
            StartCoroutine(HintRoutine());
        }
    }

    private void Update()
    {
        if (!allowedInThisScene || Time.timeScale <= 0f) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        hasAttacked = true; // คลิกแล้ว = ผู้เล่นรู้วิธีแล้ว ซ่อน hint

        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + attackCooldown;
        StartSwing();
    }

    private void StartSwing()
    {
        // ล็อกทิศไว้ตลอดการเตะ (กันตัวละครหันกลับระหว่างเตะ)
        swingFacingSign = ChooseFacing();
        if (spriteRenderer != null) spriteRenderer.flipX = swingFacingSign < 0f;

        swingEndTime = Time.time + hitStartDelay + hitActiveTime;
        StartCoroutine(AttackRoutine());
    }

    private float ChooseFacing()
    {
        float current = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        if (!autoFaceNearestEnemy) return current;

        Vector2 origin = transform.position;
        float bestDist = assistRange;
        float facing = current;

        foreach (IKickable k in KickableRegistry.All)
        {
            if (!k.CanBeKicked) continue;

            Vector2 diff = k.KickPosition - origin;
            float d = diff.magnitude;
            if (d < bestDist && Mathf.Abs(diff.x) > 0.01f)
            {
                bestDist = d;
                facing = diff.x > 0f ? 1f : -1f;
            }
        }

        return facing;
    }

    private IEnumerator AttackRoutine()
    {
        if (animator != null && hasTrigger)
        {
            animator.SetTrigger(attackTrigger);
        }

        yield return new WaitForSeconds(hitStartDelay);

        // กล่องโจมตีค้างทำงาน — ตรวจทุกเฟรม
        float elapsed = 0f;
        while (elapsed < hitActiveTime)
        {
            ApplyHit();
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void ApplyHit()
    {
        Vector2 origin = transform.position;

        for (int i = KickableRegistry.All.Count - 1; i >= 0; i--)
        {
            IKickable k = KickableRegistry.All[i];
            if (!k.CanBeKicked) continue;

            Vector2 local = k.KickPosition - origin;
            float along = local.x * swingFacingSign; // + = ด้านหน้า
            float r = k.KickRadius;

            bool inside = along >= -hitBackward - r
                          && along <= hitForward + r
                          && Mathf.Abs(local.y) <= hitHalfHeight + r;

            if (inside)
            {
                k.Kick(origin);
            }
        }
    }

    // ───────── Hint ─────────

    private IEnumerator HintRoutine()
    {
        yield return new WaitForSeconds(hintStartDelay);
        if (hasAttacked) yield break;

        TextMeshPro tmp = CreateHint();

        yield return FadeHint(tmp, 0f, 1f, 0.3f);

        float shown = 0f;
        while (!hasAttacked && shown < hintDuration)
        {
            shown += Time.deltaTime;
            yield return null;
        }

        yield return FadeHint(tmp, 1f, 0f, 0.4f);
        if (tmp != null) Destroy(tmp.gameObject);
    }

    private TextMeshPro CreateHint()
    {
        GameObject go = new GameObject("AttackHint");
        go.transform.SetParent(transform, false);

        // Player ถูกย่อ scale อยู่ → ชดเชยให้ข้อความมีขนาด/ความสูงตามหน่วยโลกจริง
        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        go.transform.localScale = Vector3.one / parentScale;
        go.transform.localPosition = new Vector3(0f, hintHeight / parentScale, 0f);

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = hintText;
        tmp.fontSize = hintFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = new Color(1f, 1f, 1f, 0f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 0, 0, 0);

        MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.sortingLayerName = "Characters";
            meshRenderer.sortingOrder = 50;
        }

        return tmp;
    }

    private IEnumerator FadeHint(TextMeshPro tmp, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration && tmp != null)
        {
            t += Time.deltaTime;
            SetHintAlpha(tmp, Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        if (tmp != null) SetHintAlpha(tmp, to);
    }

    private static void SetHintAlpha(TextMeshPro tmp, float a)
    {
        tmp.color = new Color(1f, 1f, 1f, a);
        tmp.outlineColor = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * 255f));
    }

    // ───────── Helpers ─────────

    private bool IsSceneAllowed()
    {
        if (enabledScenes == null || enabledScenes.Length == 0) return true;

        string current = SceneManager.GetActiveScene().name;
        foreach (string s in enabledScenes)
        {
            if (s == current) return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        // กรอบแดง = กล่องโจมตี
        float facing = 1f;
        if (Application.isPlaying) facing = swingFacingSign;
        else if (spriteRenderer != null && spriteRenderer.flipX) facing = -1f;

        float length = hitForward + hitBackward;
        float centerOffset = (hitForward - hitBackward) * 0.5f;
        Vector3 center = transform.position + new Vector3(centerOffset * facing, 0f, 0f);
        Vector3 size = new Vector3(length, hitHalfHeight * 2f, 0f);

        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.12f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.95f);
        Gizmos.DrawWireCube(center, size);
    }
}