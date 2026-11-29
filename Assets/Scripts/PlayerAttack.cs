using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>ศัตรูที่ผู้เล่นเตะได้ (DogAI ใช้ตัวนี้)</summary>
public interface IKickable
{
    void Kick(Vector2 kickerPosition);
}

/// <summary>
/// วางบน Player prefab คลิกซ้ายเพื่อโจมตี:
/// เล่น animation (trigger "attack") → รอ hitDelay → ตรวจศัตรูในระยะด้านหน้า แล้วเรียก Kick()
/// ใช้ได้เฉพาะซีนที่อยู่ใน enabledScenes (ปล่อยว่าง = ใช้ได้ทุกซีน)
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    [Header("References (ปล่อยว่างได้ จะหาเอง)")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Attack")]
    [SerializeField] private string attackTrigger = "attack";
    [SerializeField] private float attackCooldown = 0.45f;
    [Tooltip("เวลาจากกดคลิกถึงจังหวะเท้ากระทบ (ปรับให้ตรงกับเฟรมใน animation)")]
    [SerializeField] private float hitDelay = 0.15f;
    [Tooltip("ระยะจากตัวผู้เล่นไปยังศูนย์กลางวงโจมตี (หน่วยโลก)")]
    [SerializeField] private float attackRange = 1.4f;
    [SerializeField] private float attackRadius = 1f;

    [Header("Scenes")]
    [Tooltip("ซีนที่ใช้โจมตีได้ ปล่อยว่าง = ทุกซีน")]
    [SerializeField] private string[] enabledScenes = { "Level2" };

    private float nextAttackTime;
    private bool allowedInThisScene;
    private bool hasTrigger;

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

    private void Update()
    {
        if (!allowedInThisScene || Time.timeScale <= 0f) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + attackCooldown;
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        if (animator != null && hasTrigger)
        {
            animator.SetTrigger(attackTrigger);
        }

        yield return new WaitForSeconds(hitDelay);

        DoHit();
    }

    private void DoHit()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(GetHitCenter(), attackRadius);

        foreach (Collider2D hit in hits)
        {
            IKickable kickable = hit.GetComponentInParent<IKickable>();
            if (kickable != null)
            {
                kickable.Kick(transform.position);
            }
        }
    }

    private Vector2 GetFacing()
    {
        return spriteRenderer != null && spriteRenderer.flipX ? Vector2.left : Vector2.right;
    }

    private Vector2 GetHitCenter()
    {
        return (Vector2)transform.position + GetFacing() * attackRange;
    }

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
        // ดูวงโจมตีใน Scene view (ตอนเลือก Player)
        Vector2 facing = Application.isPlaying ? GetFacing() : Vector2.right;
        Vector2 center = (Vector2)transform.position + facing * attackRange;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(center, attackRadius);
    }
}