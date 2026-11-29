using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// โจรใน Level3:
///   Waiting    → (โหมดวางเองในซีน) รอ startDelay วินาที (ซ่อนอยู่)
///   Chasing    → โผล่จากขอบจอ (SpawnManager สร้างให้ หรือ Appear เอง) วิ่งเข้าใส่ผู้เล่น (หันหน้าหาผู้เล่นตลอด)
///   Struggling → ถึงตัวผู้เล่น: ล็อกการเดิน เล่นแอนิเมชันแย่งกระเป๋า (struggleFrames)
///                ต้อง "คลิกซ้ายรัวๆ" เพื่อเพิ่มเกจ (เกจลดลงเองเรื่อยๆ ถ้าไม่คลิก)
///                เกจเต็ม = ผู้เล่นชนะ / เกจหมด = โจรชนะ ผู้เล่นเสียเลือด
///   Fleeing    → โจรวิ่งหนีออกนอกจอแล้วหายไป ผู้เล่นขยับได้อีกครั้ง (ทั้งสองกรณี)
/// UI เกจสร้างเองตอนรัน (ไม่ต้องทำ Canvas) ลอยเหนือหัวผู้เล่น
/// </summary>
public class ThiefAI : MonoBehaviour
{
    private enum State { Waiting, Chasing, Struggling, Fleeing }
    public enum SpawnSide { Right, Left, Random }

    [Header("Appear")]
    [Tooltip("ติ๊ก = โจรถูก SpawnManager สร้างที่ขอบจอ แล้ววิ่งไล่ผู้เล่นทันที (ไม่ซ่อน/ไม่รอ)\nไม่ติ๊ก = วางโจรไว้ในซีนเอง ซ่อนตัวแล้วโผล่เองหลัง Start Delay")]
    [SerializeField] private bool spawnedBySpawnManager = true;
    [Tooltip("(ใช้เมื่อไม่ติ๊กข้างบน) รอกี่วินาทีหลังเริ่มด่านก่อนโจรโผล่")]
    [SerializeField] private float startDelay = 4f;
    [SerializeField] private SpawnSide spawnSide = SpawnSide.Right;
    [Tooltip("โผล่ห่างขอบจอออกไปเท่านี้")]
    [SerializeField] private float spawnMargin = 2f;

    [Header("Chase")]
    [Tooltip("ผู้เล่นเดิน 5 วิ่ง ~8 ตั้งให้เร็วกว่านี้ถ้าอยากให้หนีไม่พ้น")]
    [SerializeField] private float runSpeed = 9f;
    [Tooltip("ห่างผู้เล่นเท่านี้ = จับกระเป๋าได้ เริ่มแย่งกัน")]
    [SerializeField] private float grabRange = 1.3f;

    [Header("Look")]
    [Tooltip("ติ๊กถ้าภาพโจรต้นฉบับหันไปทางขวา (ถ้ารันแล้วโจรหันหลังให้ผู้เล่น ให้สลับค่านี้)")]
    [SerializeField] private bool runSpriteFacesRight = true;

    [Header("Struggle (แย่งกระเป๋า)")]
    [Range(0f, 1f)] [SerializeField] private float startGauge = 0.2f;
    [Tooltip("เกจเพิ่มต่อการคลิก 1 ครั้ง (1 = เต็ม)")]
    [SerializeField] private float gainPerClick = 0.09f;
    [Tooltip("เกจลดต่อวินาทีถ้าไม่คลิก (โจรดึงกลับ)")]
    [SerializeField] private float decayPerSecond = 0.18f;
    [Tooltip("ระยะโจรยืนห่างจากผู้เล่นตอนแย่งกัน")]
    [SerializeField] private float holdDistance = 1.1f;
    [Tooltip("เกจยิ่งสูง โจรยิ่งโดนดันออกไปไกลเท่านี้")]
    [SerializeField] private float pushBackDistance = 0.8f;
    [SerializeField] private float shakeAmount = 0.08f;

    [Tooltip("ช่วงแรกของการแย่ง (วินาที) เกจยังไม่ลด กันแพ้ทันทีก่อนทันตั้งตัว")]
    [SerializeField] private float graceTime = 1.5f;
    [Tooltip("เลือดที่ผู้เล่นเสียเมื่อเกจหมด (โจรแย่งกระเป๋าไปได้)")]
    [SerializeField] private int damageToPlayer = 2;

    [Header("Struggle Animation (MainThungs)")]
    [Tooltip("ลากสไปรต์ MainThungs_0..2 ใส่ที่นี่ (เปิดลูกศรของ MainThungs.png เลือกทั้ง 3 รูป แล้วลากมาวางบนชื่อช่องนี้)")]
    [SerializeField] private Sprite[] struggleFrames;
    [SerializeField] private float struggleFps = 8f;
    [Tooltip("ขยับตำแหน่งภาพแย่งกระเป๋า (X จะกลับด้านตามฝั่งที่โจรยืน) ใช้ปรับให้ภาพตรงกับตัวผู้เล่น")]
    [SerializeField] private Vector2 struggleOffset = Vector2.zero;
    [Tooltip("ซ่อนผู้เล่นระหว่างแย่ง และวางภาพ MainThungs ทับตำแหน่งผู้เล่น (ใช้เมื่อภาพวาดผู้เล่นมาด้วย)")]
    [SerializeField] private bool hidePlayerWhileStruggling = true;

    [Header("Flee (หลังจบการแย่ง)")]
    [SerializeField] private float fleeSpeed = 13f;
    [SerializeField] private float despawnMargin = 3f;
    [SerializeField] private float fleeMaxTime = 8f;

    [Header("Gauge UI")]
    [SerializeField] private string promptText = "CLICK!";
    [SerializeField] private float gaugeWidth = 3f;
    [SerializeField] private float gaugeThickness = 0.3f;
    [Tooltip("ความสูงของเกจเหนือจุดกลางตัวผู้เล่น")]
    [SerializeField] private float gaugeHeight = 2.4f;

    [Header("Events")]
    public UnityEvent onStruggleStarted;
    [Tooltip("เรียกตอนผู้เล่นแย่งกระเป๋าชนะ (เช่น ต่อด้วยจบด่าน/คัตซีน)")]
    public UnityEvent onStruggleWon;
    [Tooltip("เรียกตอนเกจหมด โจรแย่งกระเป๋าไปได้")]
    public UnityEvent onStruggleLost;

    private State state = State.Waiting;
    private SpriteRenderer sr;
    private PlayerController player;
    private Camera cam;

    private float timer;
    private float gauge;
    private float side = 1f;          // โจรอยู่ฝั่งไหนของผู้เล่น (+1 = ขวา)
    private float fleeTimer;
    private float struggleTime;
    private float frameTimer;
    private Animator anim;
    private SpriteRenderer[] playerSrs;
    private PlayerHealth playerHealth;
    private Vector2 fleeDir;

    // UI (สร้างตอนรัน)
    private GameObject uiRoot;
    private Transform uiFill;
    private SpriteRenderer uiFillRenderer;
    private TextMeshPro uiText;
    private float uiPunch;
    private static Sprite whiteSprite;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();

        if (spawnedBySpawnManager)
        {
            state = State.Chasing; // SpawnManager วางตำแหน่งให้แล้ว วิ่งไล่ได้เลย
            EnterCombatMusic();
        }
        else if (sr != null)
        {
            sr.enabled = false; // ซ่อนไว้จนถึงเวลาโผล่
        }
    }

    private void Start()
    {
        cam = Camera.main;
        FindPlayer();
    }

    private void Update()
    {
        if (cam == null) cam = Camera.main;

        switch (state)
        {
            case State.Waiting: UpdateWaiting(); break;
            case State.Chasing: UpdateChasing(); break;
            case State.Struggling: UpdateStruggling(); break;
            case State.Fleeing: UpdateFleeing(); break;
        }
    }

    // ───────── Waiting / Appear ─────────

    private void UpdateWaiting()
    {
        timer += Time.deltaTime;
        if (timer < startDelay) return;

        if (player == null) FindPlayer();
        if (player == null || cam == null) return;

        Appear();
    }

    private void Appear()
    {
        bool fromRight = spawnSide == SpawnSide.Right
                         || (spawnSide == SpawnSide.Random && Random.value < 0.5f);

        float halfWidth = cam.orthographicSize * cam.aspect;
        float x = cam.transform.position.x + (fromRight ? 1f : -1f) * (halfWidth + spawnMargin);
        float y = player.transform.position.y;

        transform.position = new Vector3(x, y, transform.position.z);
        if (sr != null) sr.enabled = true;

        state = State.Chasing;
        EnterCombatMusic();
    }

    // ───────── Chasing ─────────

    private void UpdateChasing()
    {
        if (player == null) { FindPlayer(); if (player == null) return; }

        Vector2 pos = transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - pos;
        float dist = toPlayer.magnitude;

        FaceX(toPlayer.x); // หันหน้าเข้าหาผู้เล่น

        if (dist <= grabRange)
        {
            BeginStruggle();
            return;
        }

        Vector2 next = pos + toPlayer.normalized * runSpeed * Time.deltaTime;
        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }

    // ───────── Struggling ─────────

    private void BeginStruggle()
    {
        state = State.Struggling;
        gauge = startGauge;

        Vector2 diff = (Vector2)transform.position - (Vector2)player.transform.position;
        side = diff.x >= 0f ? 1f : -1f;

        player.MovementLocked = true;
        struggleTime = 0f;
        frameTimer = 0f;

        if (struggleFrames != null && struggleFrames.Length > 0 && sr != null)
        {
            if (anim != null) anim.enabled = false; // กัน animation วิ่งมาทับภาพแย่งกระเป๋า
            sr.sprite = struggleFrames[0];
        }

        if (hidePlayerWhileStruggling)
        {
            // ซ่อนสไปรต์ผู้เล่นทุกตัว (ภาพ MainThungs วาดผู้เล่นมาในภาพแล้ว)
            playerSrs = player.GetComponentsInChildren<SpriteRenderer>();
            foreach (SpriteRenderer p in playerSrs) p.enabled = false;
        }

        CreateGaugeUI();
        onStruggleStarted?.Invoke();
    }

    private void UpdateStruggling()
    {
        if (player == null) { FindPlayer(); if (player == null) return; }

        // คลิกรัวๆ = เกจเพิ่ม
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            gauge += gainPerClick;
            uiPunch = 1f;
            // ประกายตรงจุดที่แย่งกระเป๋ากัน
            HitEffects.Burst(Vector3.Lerp(transform.position, player.transform.position, 0.5f),
                             new Color(1f, 0.9f, 0.4f), 5, 4f, 0.12f);
        }

        // โจรดึงกลับ = เกจลดเอง (หลังช่วง grace)
        struggleTime += Time.deltaTime;
        if (struggleTime > graceTime) gauge -= decayPerSecond * Time.deltaTime;
        gauge = Mathf.Clamp01(gauge);

        AnimateStruggle();

        // โจรยืนประชิดผู้เล่น: เกจสูง → โดนดันออกไกลขึ้น + สั่น
        Vector3 playerPos = player.transform.position;
        // ซ่อนผู้เล่น = ภาพ MainThungs มีผู้เล่นอยู่ในภาพ ให้วางภาพทับตำแหน่งผู้เล่นเลย
        float dist = hidePlayerWhileStruggling ? 0f : holdDistance + gauge * pushBackDistance;
        Vector2 shake = Random.insideUnitCircle * shakeAmount * (1f - gauge * 0.5f);

        transform.position = new Vector3(
            playerPos.x + side * dist + shake.x + struggleOffset.x * side,
            playerPos.y + shake.y + struggleOffset.y,
            transform.position.z);

        FaceX(-side); // หันเข้าหาผู้เล่น

        UpdateGaugeUI(playerPos);

        if (gauge >= 1f)
        {
            WinStruggle();
        }
        else if (gauge <= 0f && struggleTime > graceTime)
        {
            LoseStruggle();
        }
    }

    private void AnimateStruggle()
    {
        if (sr == null || struggleFrames == null || struggleFrames.Length == 0) return;

        frameTimer += Time.deltaTime * struggleFps;
        sr.sprite = struggleFrames[(int)frameTimer % struggleFrames.Length];
    }

    /// <summary>จบการแย่ง: ลบเกจ ปลดล็อกผู้เล่น คืนภาพ/อนิเมชันวิ่ง แล้วให้โจรวิ่งหนี</summary>
    private void EndStruggle()
    {
        DestroyGaugeUI();
        RestoreVisuals();

        if (player != null) player.MovementLocked = false;

        fleeDir = new Vector2(side, 0f); // หนีออกไปทางฝั่งที่ยืนอยู่
        fleeTimer = 0f;
        state = State.Fleeing;
        LeaveCombatMusic();
    }

    private void ShowPlayer()
    {
        if (playerSrs == null) return;
        foreach (SpriteRenderer p in playerSrs) if (p != null) p.enabled = true;
        playerSrs = null;
    }

    private void RestoreVisuals()
    {
        if (anim != null) anim.enabled = true;
        ShowPlayer();
    }

    private void LoseStruggle()
    {
        EndStruggle();

        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) playerHealth.DamagePlayer(damageToPlayer);

        onStruggleLost?.Invoke();
    }

    private void WinStruggle()
    {
        HitEffects.Burst(transform.position, new Color(0.5f, 1f, 0.5f), 16, 7f, 0.2f); // ชนะ
        EndStruggle();
        onStruggleWon?.Invoke();
    }

    // ───────── Fleeing ─────────

    private void UpdateFleeing()
    {
        Vector3 p = transform.position;
        p += (Vector3)(fleeDir * fleeSpeed * Time.deltaTime);
        transform.position = p;

        FaceX(fleeDir.x); // หันไปทางที่วิ่งหนี

        fleeTimer += Time.deltaTime;
        if (fleeTimer > fleeMaxTime || IsFarOutsideScreen())
        {
            Destroy(gameObject);
        }
    }

    private bool IsFarOutsideScreen()
    {
        if (cam == null) return false;

        float halfWidth = cam.orthographicSize * cam.aspect;
        float dx = Mathf.Abs(transform.position.x - cam.transform.position.x);
        return dx > halfWidth + despawnMargin;
    }

    // ───────── Helpers ─────────

    private void FindPlayer()
    {
        player = FindFirstObjectByType<PlayerController>();
    }

    /// <summary>หันหน้าไปทางทิศ dirX (บวก = ขวา)</summary>
    private void FaceX(float dirX)
    {
        if (sr == null || Mathf.Abs(dirX) < 0.01f) return;

        bool goingRight = dirX > 0f;
        sr.flipX = runSpriteFacesRight ? !goingRight : goingRight;
    }

    // ───────── Gauge UI (สร้างด้วยโค้ด) ─────────

    private void CreateGaugeUI()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            // pivot ซ้าย-กลาง, 1 pixel = 1 หน่วยโลก → ใช้ scale.x เป็นความกว้างได้เลย
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        }

        uiRoot = new GameObject("BagStruggleUI");

        float pad = 0.08f;

        // พื้นหลังเกจ
        GameObject bg = new GameObject("BG");
        bg.transform.SetParent(uiRoot.transform, false);
        bg.transform.localPosition = new Vector3(-(gaugeWidth + pad * 2f) * 0.5f, 0f, 0f);
        bg.transform.localScale = new Vector3(gaugeWidth + pad * 2f, gaugeThickness + pad * 2f, 1f);
        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = whiteSprite;
        bgSr.color = new Color(0f, 0f, 0f, 0.85f);
        bgSr.sortingLayerName = "Characters";
        bgSr.sortingOrder = 60;

        // แถบเกจ
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(uiRoot.transform, false);
        fill.transform.localPosition = new Vector3(-gaugeWidth * 0.5f, 0f, 0f);
        fill.transform.localScale = new Vector3(0.001f, gaugeThickness, 1f);
        uiFillRenderer = fill.AddComponent<SpriteRenderer>();
        uiFillRenderer.sprite = whiteSprite;
        uiFillRenderer.sortingLayerName = "Characters";
        uiFillRenderer.sortingOrder = 61;
        uiFill = fill.transform;

        // ข้อความ CLICK!
        GameObject textGo = new GameObject("Prompt");
        textGo.transform.SetParent(uiRoot.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        uiText = textGo.AddComponent<TextMeshPro>();
        uiText.text = promptText;
        uiText.fontSize = 5f;
        uiText.fontStyle = FontStyles.Bold;
        uiText.alignment = TextAlignmentOptions.Center;
        uiText.textWrappingMode = TextWrappingModes.NoWrap;
        uiText.color = Color.white;
        uiText.outlineWidth = 0.25f;
        uiText.outlineColor = new Color32(0, 0, 0, 255);
        MeshRenderer textRenderer = textGo.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.sortingLayerName = "Characters";
            textRenderer.sortingOrder = 62;
        }

        UpdateGaugeUI(player.transform.position);
    }

    private void UpdateGaugeUI(Vector3 playerPos)
    {
        if (uiRoot == null) return;

        uiRoot.transform.position = new Vector3(playerPos.x, playerPos.y + gaugeHeight, 0f);

        if (uiFill != null)
        {
            uiFill.localScale = new Vector3(Mathf.Max(0.001f, gaugeWidth * gauge), gaugeThickness, 1f);
        }

        if (uiFillRenderer != null)
        {
            // แดง (เสี่ยงแพ้) → เขียว (ใกล้ชนะ)
            uiFillRenderer.color = Color.Lerp(new Color(1f, 0.3f, 0.2f), new Color(0.45f, 1f, 0.45f), gauge);
        }

        if (uiText != null)
        {
            // ข้อความเด้งทุกครั้งที่คลิก
            uiPunch = Mathf.MoveTowards(uiPunch, 0f, Time.deltaTime * 6f);
            uiText.transform.localScale = Vector3.one * (1f + uiPunch * 0.35f);
        }
    }

    private void DestroyGaugeUI()
    {
        if (uiRoot != null) Destroy(uiRoot);
        uiRoot = null;
        uiFill = null;
        uiFillRenderer = null;
        uiText = null;
    }

    private void OnDisable()
    {
        ReleasePlayer();
        LeaveCombatMusic();
    }

    private void OnDestroy()
    {
        ReleasePlayer();
        DestroyGaugeUI();
    }

    private bool inCombatMusic;

    private void EnterCombatMusic()
    {
        if (inCombatMusic) return;
        inCombatMusic = true;
        AudioManager.EnterCombat(AudioManager.Combat.Thief);
    }

    private void LeaveCombatMusic()
    {
        if (!inCombatMusic) return;
        inCombatMusic = false;
        AudioManager.ExitCombat(AudioManager.Combat.Thief);
    }

    private void ReleasePlayer()
    {
        // กันผู้เล่นค้างขยับไม่ได้ ถ้าโจรถูกลบ/ปิดกลางการแย่งกัน
        if (state == State.Struggling)
        {
            if (player != null) player.MovementLocked = false;
            ShowPlayer();
        }
    }
}