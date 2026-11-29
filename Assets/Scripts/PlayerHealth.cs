using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int health = 10;
    [SerializeField] private string gameOverScene = "GameOver";

    [Header("Game Over")]
    [Tooltip("ผู้เล่นยืนนิ่งก่อนเริ่มจางดำ (วินาที)")]
    [SerializeField] private float holdBeforeFade = 1f;
    [Tooltip("เวลาจางดำก่อนตัดเข้า GameOver (วินาที)")]
    [SerializeField] private float fadeDuration = 1.2f;
    [Tooltip("จอดำค้างก่อนโหลดซีน (วินาที)")]
    [SerializeField] private float blackHold = 0.3f;

    public int currentHealth { get; private set; }
    public int maxHealth { get; private set; }
    public static Action<int> OnPlayerTakeDamage;

    private bool isDead;

    private void Awake()
    {
        currentHealth = health;
        maxHealth = health;
    }

    public void DamagePlayer(int damageAmount)
    {
        if (isDead) return; // กันโดนดาเมจซ้ำหลังตายแล้ว

        currentHealth -= damageAmount;
        OnPlayerTakeDamage?.Invoke(currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        GameState.lastScene = SceneManager.GetActiveScene().name;
        FreezePlayer();
        StartCoroutine(GameOverRoutine());
    }

    /// <summary>ตายแล้วผู้เล่นยืนนิ่ง: เดินไม่ได้ โจมตีไม่ได้ ท่าทางเป็น idle</summary>
    private void FreezePlayer()
    {
        if (TryGetComponent(out PlayerController controller)) controller.MovementLocked = true;
        if (TryGetComponent(out PlayerAttack attack)) attack.enabled = false;

        if (TryGetComponent(out Rigidbody2D body)) body.linearVelocity = Vector2.zero;

        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.SetBool("isWalking", false);
            anim.speed = 1f;
        }
    }

    private IEnumerator GameOverRoutine()
    {
        // 1) ยืนนิ่งสักครู่
        yield return new WaitForSecondsRealtime(holdBeforeFade);

        // 2) ค่อยๆ จางเป็นสีดำ
        ScreenFader fader = FindFirstObjectByType<ScreenFader>();
        if (fader != null)
        {
            yield return fader.FadeTo(1f, fadeDuration);
        }
        else
        {
            yield return new WaitForSecondsRealtime(fadeDuration);
        }

        yield return new WaitForSecondsRealtime(blackHold);

        // 3) ตัดเข้า GameOver
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameOverScene);
    }
}