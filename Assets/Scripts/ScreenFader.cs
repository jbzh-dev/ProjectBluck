using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// วางบน Image สีดำเต็มจอ (Canvas ที่ Sort Order สูงสุด)
/// - ใน Cutscene: ติ๊ก startBlack = true, fadeInOnStart = false แล้วให้ CutsceneController สั่งเอง
/// - ใน Level1:   ติ๊ก startBlack = true, fadeInOnStart = true  จะสว่างขึ้นเองตอนเริ่มเกม
/// </summary>
[RequireComponent(typeof(Image))]
public class ScreenFader : MonoBehaviour
{
    [SerializeField] private Image fadeImage;
    [SerializeField] private bool startBlack = true;
    [SerializeField] private bool fadeInOnStart = false;
    [SerializeField] private float fadeInDuration = 1.5f;

    private void Awake()
    {
        if (fadeImage == null) fadeImage = GetComponent<Image>();

        fadeImage.raycastTarget = false; // ไม่ให้ภาพดำบังการคลิกปุ่ม
        SetAlpha(startBlack ? 1f : 0f);
    }

    private void Start()
    {
        if (fadeInOnStart)
        {
            StartCoroutine(FadeTo(0f, fadeInDuration));
        }
    }

    // ใช้ unscaledDeltaTime เผื่อ timeScale ถูกตั้งเป็น 0 จากที่อื่น
    public IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = fadeImage.color.a;

        if (duration <= 0f)
        {
            SetAlpha(targetAlpha);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    private void SetAlpha(float a)
    {
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }
}