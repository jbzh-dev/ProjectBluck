using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// หลอดเลือด + เอฟเฟกต์ตอนเลือดลด (สร้างเองด้วยโค้ด ไม่ต้องตั้งค่าเพิ่ม):
///   • แถบ "ผี" สีเหลืองค้างอยู่ที่เลือดเดิม แล้วค่อยๆ ไหลลงมาตามหลังหลอดจริง
///   • หลอดวาบขาวแล้วกลับเป็นสีเดิม + หลอดสั่น
///   • เลือดเหลือน้อย (≤ 1/3) หลอดกะพริบเป็นสีแดงเรื่อยๆ
/// </summary>
public class HUD : MonoBehaviour
{
    [SerializeField] private Image fill;

    [Header("Damage Effect")]
    [SerializeField] private Color ghostColor = new Color(1f, 0.85f, 0.25f, 1f);
    [Tooltip("แถบผีค้างไว้กี่วินาทีก่อนเริ่มไหลลง")]
    [SerializeField] private float ghostDelay = 0.4f;
    [Tooltip("ความเร็วที่แถบผีไหลลง (สัดส่วนของหลอดต่อวินาที)")]
    [SerializeField] private float ghostDrainSpeed = 0.6f;
    [SerializeField] private float flashDuration = 0.25f;
    [SerializeField] private float shakeDuration = 0.3f;
    [Tooltip("ระยะสั่น (พิกเซลบน Canvas)")]
    [SerializeField] private float shakeAmount = 8f;

    [Header("Low Health")]
    [Range(0f, 1f)] [SerializeField] private float lowHealthThreshold = 0.34f;
    [SerializeField] private Color lowHealthColor = new Color(1f, 0.25f, 0.25f, 1f);

    private int maxHealth;

    private Image ghost;
    private Color baseColor = Color.white;
    private float ghostWait;
    private float flashTime;
    private float shakeTime;
    private RectTransform shakeTarget;
    private Vector2 shakeBasePos;

    private void Awake()
    {
        if (fill == null)
        {
            Debug.LogError("HUD requires a fill Image.", this);
            return;
        }

        baseColor = fill.color;
        CreateGhost();
        ChooseShakeTarget();
    }

    private void OnEnable()
    {
        GameController.OnPlayerSpawned += SetupHealthbar;
        PlayerHealth.OnPlayerTakeDamage += UpdateBar;
    }

    private void OnDisable()
    {
        GameController.OnPlayerSpawned -= SetupHealthbar;
        PlayerHealth.OnPlayerTakeDamage -= UpdateBar;
        StopShake();
    }

    private void SetupHealthbar(GameObject playerObject)
    {
        if (playerObject == null || !playerObject.TryGetComponent<PlayerHealth>(out var playerHealth))
        {
            Debug.LogError("HUD could not find PlayerHealth on the spawned player.", this);
            return;
        }

        maxHealth = playerHealth.maxHealth;
        UpdateBar(playerHealth.currentHealth);
    }

    private void UpdateBar(int currentHealth)
    {
        if (fill == null) return;

        float target = maxHealth > 0 ? Mathf.Clamp01((float)currentHealth / maxHealth) : 0f;
        bool tookDamage = target < fill.fillAmount - 0.0001f;

        fill.fillAmount = target;

        if (tookDamage)
        {
            ghostWait = ghostDelay;     // แถบผีค้างที่เลือดเดิมก่อน
            flashTime = flashDuration;  // หลอดวาบขาว
            BeginShake();
        }
        else if (ghost != null)
        {
            ghost.fillAmount = target;  // เริ่มด่าน/เพิ่มเลือด ไม่ต้องมีแถบผี
        }
    }

    private void Update()
    {
        if (fill == null) return;

        UpdateGhost();
        UpdateColor();
        UpdateShake();
    }

    // ───────── แถบผี ─────────

    private void CreateGhost()
    {
        // ก๊อปหลอดจริงมาไว้ข้างหลัง (ลำดับก่อนหน้าหลอดจริง = วาดทับหลังหลอด)
        GameObject go = Instantiate(fill.gameObject, fill.transform.parent);
        go.name = "DamageGhost";
        go.transform.SetSiblingIndex(fill.transform.GetSiblingIndex());

        ghost = go.GetComponent<Image>();
        ghost.color = ghostColor;
        ghost.raycastTarget = false;
        ghost.fillAmount = fill.fillAmount;
    }

    private void UpdateGhost()
    {
        if (ghost == null) return;

        if (ghost.fillAmount < fill.fillAmount)
        {
            ghost.fillAmount = fill.fillAmount; // เลือดเพิ่ม → ตามทันที
            return;
        }

        if (ghostWait > 0f)
        {
            ghostWait -= Time.unscaledDeltaTime;
            return;
        }

        ghost.fillAmount = Mathf.MoveTowards(ghost.fillAmount, fill.fillAmount, ghostDrainSpeed * Time.unscaledDeltaTime);
    }

    // ───────── สีหลอด (วาบขาว / เลือดน้อยกะพริบ) ─────────

    private void UpdateColor()
    {
        if (flashTime > 0f)
        {
            flashTime -= Time.unscaledDeltaTime;
            fill.color = Color.Lerp(baseColor, Color.white, Mathf.Clamp01(flashTime / flashDuration));
            return;
        }

        bool low = fill.fillAmount > 0f && fill.fillAmount <= lowHealthThreshold;
        if (low)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
            fill.color = Color.Lerp(baseColor, lowHealthColor, pulse * 0.7f);
        }
        else
        {
            fill.color = baseColor;
        }
    }

    // ───────── สั่น ─────────

    private void ChooseShakeTarget()
    {
        // สั่นทั้งกรอบหลอด (parent ของหลอด) ถ้า parent ไม่ใช่ Canvas ไม่งั้นสั่นเฉพาะหลอด
        RectTransform parent = fill.transform.parent as RectTransform;
        shakeTarget = (parent != null && parent.GetComponent<Canvas>() == null)
            ? parent
            : fill.rectTransform;
    }

    private void BeginShake()
    {
        if (shakeTarget == null) return;
        if (shakeTime <= 0f) shakeBasePos = shakeTarget.anchoredPosition; // จำตำแหน่งจริงก่อนเริ่มสั่น
        shakeTime = shakeDuration;
    }

    private void UpdateShake()
    {
        if (shakeTarget == null || shakeTime <= 0f) return;

        shakeTime -= Time.unscaledDeltaTime;
        if (shakeTime <= 0f)
        {
            StopShake();
            return;
        }

        float k = shakeTime / shakeDuration;
        shakeTarget.anchoredPosition = shakeBasePos + Random.insideUnitCircle * shakeAmount * k;
    }

    private void StopShake()
    {
        if (shakeTarget != null && shakeTime > 0f) shakeTarget.anchoredPosition = shakeBasePos;
        shakeTime = 0f;
    }
}