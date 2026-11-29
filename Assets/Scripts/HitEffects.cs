using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// เอฟเฟกต์ภาพตอนโดนตี/ปะทะ — โหลดเองอัตโนมัติ ไม่ต้องวางในซีน ไม่ต้องตั้งค่า
///   โดนดาเมจทุกแบบ (จักรยานชน / หมากัด / โจรแย่งกระเป๋า) → จอวาบแดง + ผู้เล่นกะพริบแดง + ตัวเลข -N ลอยขึ้น
///   HitEffects.Burst(...) → เศษกระจายตัว (ใช้กับจุดชน / เตะหมา / คลิกแย่งกระเป๋า)
/// ทุกอย่างสร้างด้วยโค้ดตอนรัน
/// </summary>
public class HitEffects : MonoBehaviour
{
    private static HitEffects instance;
    private static Sprite square;

    private Image flashImage;
    private int lastHealth = -1;
    private Coroutine flashRoutine;
    private Coroutine blinkRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        new GameObject("HitEffects").AddComponent<HitEffects>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        BuildFlashOverlay();
        PlayerHealth.OnPlayerTakeDamage += OnDamage;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        PlayerHealth.OnPlayerTakeDamage -= OnDamage;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        lastHealth = -1; // ซีนใหม่ = เลือดเต็มใหม่
        if (flashImage != null) SetFlashAlpha(0f);
    }

    // ───────── ดาเมจ ─────────

    private void OnDamage(int currentHealth)
    {
        PlayerHealth ph = FindFirstObjectByType<PlayerHealth>();
        if (lastHealth < 0 && ph != null) lastHealth = ph.maxHealth;

        int damage = Mathf.Max(1, lastHealth - currentHealth);
        lastHealth = currentHealth;

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(ScreenFlash());

        if (ph != null)
        {
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            blinkRoutine = StartCoroutine(BlinkPlayer(ph.GetComponentsInChildren<SpriteRenderer>()));
            StartCoroutine(FloatingText("-" + damage, ph.transform.position + Vector3.up * 2f, new Color(1f, 0.25f, 0.2f)));
            Burst(ph.transform.position, new Color(1f, 0.3f, 0.25f), 10, 4f);
        }
    }

    private void BuildFlashOverlay()
    {
        GameObject canvasGo = new GameObject("HitFlashCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        GameObject imgGo = new GameObject("Flash");
        imgGo.transform.SetParent(canvasGo.transform, false);
        flashImage = imgGo.AddComponent<Image>();
        flashImage.raycastTarget = false;
        RectTransform rt = flashImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        SetFlashAlpha(0f);
    }

    private void SetFlashAlpha(float a)
    {
        flashImage.color = new Color(0.85f, 0f, 0f, a);
    }

    private IEnumerator ScreenFlash()
    {
        const float peak = 0.38f, duration = 0.4f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetFlashAlpha(Mathf.Lerp(peak, 0f, t / duration));
            yield return null;
        }
        SetFlashAlpha(0f);
    }

    private IEnumerator BlinkPlayer(SpriteRenderer[] renderers)
    {
        Color[] original = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) original[i] = new Color(1f, 1f, 1f, renderers[i].color.a); // ผู้เล่นปกติสีขาว (กันค้างแดงถ้าโดนซ้อน)

        for (int n = 0; n < 4; n++)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = new Color(1f, 0.35f, 0.35f, original[i].a);
            yield return new WaitForSecondsRealtime(0.06f);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = original[i];
            yield return new WaitForSecondsRealtime(0.06f);
        }
    }

    // ───────── ตัวเลขลอย ─────────

    private IEnumerator FloatingText(string text, Vector3 start, Color color)
    {
        GameObject go = new GameObject("FloatingText");
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = color;
        tmp.outlineWidth = 0.3f;
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) { mr.sortingLayerName = "Characters"; mr.sortingOrder = 90; }

        const float duration = 0.9f;
        float t = 0f;
        while (t < duration && go != null)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duration;
            go.transform.position = start + Vector3.up * (k * 1.3f);
            float pop = k < 0.15f ? Mathf.Lerp(0.6f, 1.3f, k / 0.15f) : Mathf.Lerp(1.3f, 1f, (k - 0.15f) * 2f);
            go.transform.localScale = Vector3.one * Mathf.Max(0.8f, pop);
            Color c = color; c.a = k < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.6f) / 0.4f);
            tmp.color = c;
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    // ───────── เศษกระจาย (เรียกจากสคริปต์อื่น) ─────────

    /// <summary>เศษสี่เหลี่ยมเล็กๆ กระจายออกจาก position แล้วจางหาย</summary>
    public static void Burst(Vector3 position, Color color, int count = 8, float speed = 5f, float size = 0.16f)
    {
        if (instance == null) return;
        instance.StartCoroutine(instance.BurstRoutine(position, color, count, speed, size));
    }

    private IEnumerator BurstRoutine(Vector3 position, Color color, int count, float speed, float size)
    {
        if (square == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        Transform[] bits = new Transform[count];
        SpriteRenderer[] srs = new SpriteRenderer[count];
        Vector3[] vel = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Particle");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            float s = size * Random.Range(0.6f, 1.4f);
            go.transform.localScale = new Vector3(s, s, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingLayerName = "Characters";
            sr.sortingOrder = 85;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            vel[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) + 0.4f, 0f) * speed * Random.Range(0.5f, 1.2f);
            bits[i] = go.transform;
            srs[i] = sr;
        }

        const float duration = 0.45f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duration;
            for (int i = 0; i < count; i++)
            {
                if (bits[i] == null) continue;
                vel[i].y -= 9f * Time.unscaledDeltaTime; // ตกลงเล็กน้อย
                bits[i].position += vel[i] * Time.unscaledDeltaTime;
                Color c = color; c.a = 1f - k;
                srs[i].color = c;
            }
            yield return null;
        }

        for (int i = 0; i < count; i++) if (bits[i] != null) Destroy(bits[i].gameObject);
    }
}