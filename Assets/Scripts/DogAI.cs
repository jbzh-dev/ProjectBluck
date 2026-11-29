using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ตัวกลางแจกสิทธิ์ "ใครได้โจมตีตอนนี้" ให้หมาหลายตัว
/// จำกัดจำนวนที่โจมตีพร้อมกัน ตัวที่เหลือต้องรอ → ไม่รุมผู้เล่น
/// </summary>
public static class DogAttackCoordinator
{
    private static readonly List<DogAI> attackers = new List<DogAI>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        attackers.Clear(); // กัน static ค้างเมื่อปิด Domain Reload
    }

    public static bool TryAcquire(DogAI dog, int maxAttackers)
    {
        attackers.RemoveAll(d => d == null);

        if (attackers.Contains(dog)) return true;
        if (attackers.Count >= Mathf.Max(1, maxAttackers)) return false;

        attackers.Add(dog);
        return true;
    }

    public static void Release(DogAI dog)
    {
        attackers.Remove(dog);
    }
}

/// <summary>
/// AI หมา:
///   Approach → วิ่งเข้าหาผู้เล่น (ถ้าได้สิทธิ์โจมตีก็พุ่งเลย — มาตัวเดียวจึงกัดทันที)
///   Waiting  → ไม่ได้สิทธิ์: ยืนรอที่ระยะ waitRadius จนกว่าจะถึงคิว
///   Lunging  → พุ่งเข้ากัด (ทำดาเมจครั้งเดียว) แล้วปล่อยสิทธิ์ให้ตัวอื่น
///   Retreat  → ถอยออกเล็กน้อย + cooldown แล้วกลับไปรอคิว
///   Fleeing  → โดนเตะ 1 ครั้ง วิ่งหนีออกนอกจอแล้วหายไป
/// ต้องมี Collider2D (ติ๊ก Is Trigger) เพื่อให้ PlayerAttack ตรวจเจอ
/// </summary>
public class DogAI : MonoBehaviour, IKickable
{
    private enum State { Approach, Waiting, Lunging, Retreat, Fleeing }

    [Header("Speed")]
    [SerializeField] private float approachSpeed = 6f;
    [SerializeField] private float lungeSpeed = 12f;
    [SerializeField] private float retreatSpeed = 7f;
    [SerializeField] private float fleeSpeed = 14f;

    [Header("Attack")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float biteRange = 1f;
    [Tooltip("ระยะที่หมายืนรอคิวห่างจากผู้เล่น")]
    [SerializeField] private float waitRadius = 3.5f;
    [Tooltip("จำนวนหมาที่โจมตีพร้อมกันได้ (1 = ทีละตัว)")]
    [SerializeField] private int maxSimultaneousAttackers = 1;
    [Tooltip("พักหลังกัดก่อนขอสิทธิ์ใหม่ (สุ่มระหว่างสองค่า)")]
    [SerializeField] private Vector2 biteCooldownRange = new Vector2(1.2f, 2.2f);
    [SerializeField] private float retreatDistance = 2f;
    [Tooltip("พุ่งนานเกินนี้แล้วยังไม่ถึง = ยอมแพ้ กลับไปรอ")]
    [SerializeField] private float lungeTimeout = 1.5f;

    [Header("Look")]
    [Tooltip("ติ๊กถ้าสไปรต์หมาต้นฉบับหันไปทางขวา")]
    [SerializeField] private bool spriteFacesRight = false;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 14f;

    [Header("Kick (โดนเตะ)")]
    [Tooltip("ความหนาตัวหมาที่ใช้ตรวจว่าเข้ากล่องโจมตีของผู้เล่นไหม (หน่วยโลก)")]
    [SerializeField] private float kickRadius = 0.7f;
    [Tooltip("ถ้าผู้เล่นกำลังเตะอยู่ตอนหมาถึงระยะกัด → หมาโดนเตะแทนที่จะกัด (ปิดถ้าอยากให้ยากขึ้น)")]
    [SerializeField] private bool swingBeatsBite = true;

    [Header("Flee")]
    [Tooltip("ห่างขอบจอเท่านี้ถึงจะลบทิ้ง")]
    [SerializeField] private float despawnMargin = 3f;
    [SerializeField] private float fleeMaxTime = 6f;

    private State state = State.Approach;
    private PlayerHealth player;
    private PlayerAttack playerAttack;
    private SpriteRenderer spriteRenderer;
    private Camera mainCamera;

    private Vector2 basePos;            // ตำแหน่งจริงก่อนบวกการเด้ง
    private float bobTime;
    private float nextAttackAllowed;
    private float lungeTimer;
    private float fleeTimer;
    private float retreatRemaining;
    private Vector2 retreatDir;
    private Vector2 fleeDir;

    // ───────── IKickable ─────────

    public Vector2 KickPosition => transform.position;
    public float KickRadius => kickRadius;
    public bool CanBeKicked => state != State.Fleeing;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private bool inCombatMusic;

    private void OnEnable()
    {
        KickableRegistry.Register(this);

        // มีหมาในฉาก = เพลง fighting dog
        AudioManager.EnterCombat(AudioManager.Combat.Dog);
        inCombatMusic = true;
    }

    private void LeaveCombatMusic()
    {
        if (!inCombatMusic) return;
        inCombatMusic = false;
        AudioManager.ExitCombat(AudioManager.Combat.Dog);
    }

    private void Start()
    {
        mainCamera = Camera.main;
        basePos = transform.position;
        bobTime = Random.Range(0f, 10f); // ไม่ให้ทุกตัวเด้งพร้อมกัน
        FindPlayer();
    }

    private void Update()
    {
        if (state == State.Fleeing)
        {
            UpdateFlee();
            ApplyPosition(isMoving: true);
            return;
        }

        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }

        Vector2 playerPos = player.transform.position;
        Vector2 toPlayer = playerPos - basePos;
        float dist = toPlayer.magnitude;
        bool moving = false;

        switch (state)
        {
            case State.Approach:
                if (CanRequestAttack() && DogAttackCoordinator.TryAcquire(this, maxSimultaneousAttackers))
                {
                    lungeTimer = 0f;
                    state = State.Lunging;
                    AudioManager.PlayBark();
                    break;
                }

                if (dist <= waitRadius)
                {
                    state = State.Waiting;
                    break;
                }

                MoveTowards(toPlayer, approachSpeed);
                moving = true;
                break;

            case State.Waiting:
                FaceDirection(toPlayer.x);

                if (dist > waitRadius * 1.4f)
                {
                    state = State.Approach;
                }
                else if (CanRequestAttack() && DogAttackCoordinator.TryAcquire(this, maxSimultaneousAttackers))
                {
                    lungeTimer = 0f;
                    state = State.Lunging;
                    AudioManager.PlayBark();
                }
                break;

            case State.Lunging:
                lungeTimer += Time.deltaTime;
                MoveTowards(toPlayer, lungeSpeed);
                moving = true;

                if (dist <= biteRange)
                {
                    Bite(playerPos);
                }
                else if (lungeTimer > lungeTimeout)
                {
                    DogAttackCoordinator.Release(this);
                    nextAttackAllowed = Time.time + 0.5f;
                    state = State.Waiting;
                }
                break;

            case State.Retreat:
                float step = retreatSpeed * Time.deltaTime;
                basePos += retreatDir * step;
                retreatRemaining -= step;
                FaceDirection(retreatDir.x);
                moving = true;

                if (retreatRemaining <= 0f)
                {
                    state = State.Waiting;
                }
                break;
        }

        ApplyPosition(moving);
    }

    // ───────── Combat ─────────

    private bool CanRequestAttack()
    {
        return Time.time >= nextAttackAllowed;
    }

    private void Bite(Vector2 playerPos)
    {
        // ผู้เล่นกำลังเตะอยู่ → หมาโดนเตะก่อน ไม่ทันได้กัด
        if (swingBeatsBite && playerAttack != null && playerAttack.IsAttackActive)
        {
            Kick(playerPos);
            return;
        }

        player.DamagePlayer(damage);
        HitEffects.Burst(transform.position, new Color(1f, 0.9f, 0.6f), 8, 5f); // รอยกัด

        // ปล่อยสิทธิ์ทันที ตัวถัดไปจะได้พุ่งต่อ ขณะที่ตัวนี้ถอยออก
        DogAttackCoordinator.Release(this);
        nextAttackAllowed = Time.time + Random.Range(biteCooldownRange.x, biteCooldownRange.y);

        Vector2 away = basePos - playerPos;
        retreatDir = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.right;
        retreatRemaining = retreatDistance;
        state = State.Retreat;
    }

    /// <summary>ถูกเตะ 1 ครั้ง = วิ่งหนี</summary>
    public void Kick(Vector2 kickerPosition)
    {
        if (state == State.Fleeing) return;

        HitEffects.Burst(transform.position, Color.white, 12, 6f, 0.2f); // เตะโดน
        DogAttackCoordinator.Release(this);

        float dx = basePos.x - kickerPosition.x;
        float dirX = Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : (Random.value < 0.5f ? -1f : 1f);
        fleeDir = new Vector2(dirX, 0f);

        // ปิด collider กันโดนเตะซ้ำ / ไม่ขวางทาง
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
        {
            c.enabled = false;
        }

        fleeTimer = 0f;
        state = State.Fleeing;
        FaceDirection(fleeDir.x);
        LeaveCombatMusic(); // หมาโดนเตะหนีแล้ว
    }

    private void UpdateFlee()
    {
        basePos += fleeDir * fleeSpeed * Time.deltaTime;
        fleeTimer += Time.deltaTime;

        if (fleeTimer > fleeMaxTime || IsFarOutsideScreen())
        {
            Destroy(gameObject);
        }
    }

    private bool IsFarOutsideScreen()
    {
        if (mainCamera == null) return false;

        float left = mainCamera.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x;
        float right = mainCamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x;
        float x = transform.position.x;
        return x < left - despawnMargin || x > right + despawnMargin;
    }

    // ───────── Movement helpers ─────────

    private void MoveTowards(Vector2 toTarget, float speed)
    {
        if (toTarget.sqrMagnitude < 0.0001f) return;

        Vector2 dir = toTarget.normalized;
        basePos += dir * speed * Time.deltaTime;
        FaceDirection(dir.x);
    }

    private void FaceDirection(float dirX)
    {
        if (spriteRenderer == null || Mathf.Abs(dirX) < 0.01f) return;

        bool goingRight = dirX > 0f;
        spriteRenderer.flipX = spriteFacesRight ? !goingRight : goingRight;
    }

    private void ApplyPosition(bool isMoving)
    {
        float bob = 0f;
        if (isMoving)
        {
            bobTime += Time.deltaTime * bobSpeed;
            bob = Mathf.Abs(Mathf.Sin(bobTime)) * bobHeight;
        }

        transform.position = new Vector3(basePos.x, basePos.y + bob, transform.position.z);
    }

    private void FindPlayer()
    {
        player = FindFirstObjectByType<PlayerHealth>();
        if (player != null) playerAttack = player.GetComponent<PlayerAttack>();
    }

    private void OnDisable()
    {
        KickableRegistry.Unregister(this);
        DogAttackCoordinator.Release(this);
        LeaveCombatMusic();
    }

    private void OnDestroy()
    {
        DogAttackCoordinator.Release(this);
    }
}