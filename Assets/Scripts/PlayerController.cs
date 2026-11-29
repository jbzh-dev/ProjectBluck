using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Sprint (กด Shift ค้างเพื่อวิ่ง)")]
    [SerializeField] private float sprintMultiplier = 1.6f;
    [Tooltip("ความเร็วเล่น animation เดินตอนวิ่ง (1 = ปกติ)")]
    [SerializeField] private float sprintAnimSpeed = 1.4f;
    [Tooltip("ซีนที่วิ่งได้ ปล่อยว่าง = ทุกซีน")]
    [SerializeField] private string[] sprintScenes = { "Level3" };

    /// <summary>ล็อกการเดิน (เช่น ตอนแย่งกระเป๋ากับโจร)</summary>
    public bool MovementLocked { get; set; }

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rigidBody;
    private bool sprintAllowed;
    private bool isSprinting;

    private void Awake()
    {
        playerControls = new PlayerControls();
        rigidBody = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        sprintAllowed = IsSprintAllowedHere();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void Update()
    {
        PlayerInput();

        bool walking = movement.sqrMagnitude > 0f;

        isSprinting = sprintAllowed
                      && walking
                      && Keyboard.current != null
                      && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        if (animator != null)
        {
            animator.SetBool("isWalking", walking);

            // เปลี่ยนความเร็ว animation เฉพาะซีนที่วิ่งได้ ซีนอื่นไม่แตะ
            if (sprintAllowed)
            {
                animator.speed = isSprinting ? sprintAnimSpeed : 1f;
            }
        }

        if (movement.x != 0f && spriteRenderer != null)
        {
            spriteRenderer.flipX = movement.x < 0f;
        }
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void PlayerInput()
    {
        movement = MovementLocked
            ? Vector2.zero
            : playerControls.Movement.Move.ReadValue<Vector2>();
    }

    private void Move()
    {
        float speed = moveSpeed * (isSprinting ? sprintMultiplier : 1f);
        rigidBody.MovePosition(rigidBody.position + movement * speed * Time.fixedDeltaTime);
    }

    private bool IsSprintAllowedHere()
    {
        if (sprintScenes == null || sprintScenes.Length == 0) return true;

        string current = SceneManager.GetActiveScene().name;
        foreach (string s in sprintScenes)
        {
            if (s == current) return true;
        }
        return false;
    }
}