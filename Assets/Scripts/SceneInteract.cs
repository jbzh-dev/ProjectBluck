using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// วางบน NPC ที่แค่ "กด E แล้วตัดไปซีนอื่น" (เช่น Lady ใน Level3 → CutsceneEnding)
/// ผู้เล่นเข้าใกล้ = ขึ้นข้อความ "[E]" ลอยเหนือหัว NPC กด E = fade ดำ แล้วโหลดซีน
/// </summary>
public class SceneInteract : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "CutsceneEnding";
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private bool interactable = true;

    [Header("Fade")]
    [SerializeField] private float fadeOutDuration = 1f;
    [SerializeField] private float blackHoldBeforeLoad = 0.3f;

    [Header("Prompt")]
    [SerializeField] private bool showPrompt = true;
    [SerializeField] private string promptText = "[E]";
    [Tooltip("สูงเหนือจุด pivot ของ NPC (หน่วยโลก)")]
    [SerializeField] private float promptHeight = 2.2f;
    [SerializeField] private float promptSize = 4f;

    private Transform player;
    private TextMeshPro prompt;
    private bool loading;

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else Debug.LogError("SceneInteract could not find an object tagged Player.", this);
    }

    /// <summary>เปิด/ปิดการคุยได้จากภายนอก เช่น UnityEvent ของ ThiefAI</summary>
    public void SetInteractable(bool value) { interactable = value; }

    private void Update()
    {
        bool inRange = interactable && !loading && player != null &&
                       Vector2.Distance(transform.position, player.position) <= interactionRange;

        UpdatePrompt(inRange);

        if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            loading = true;
            UpdatePrompt(false);
            StartCoroutine(LoadRoutine());
        }
    }

    private IEnumerator LoadRoutine()
    {
        ScreenFader fader = FindFirstObjectByType<ScreenFader>();
        if (fader != null) yield return fader.FadeTo(1f, fadeOutDuration);
        yield return new WaitForSecondsRealtime(blackHoldBeforeLoad);

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneToLoad);
    }

    private void UpdatePrompt(bool visible)
    {
        if (!showPrompt) return;

        if (visible && prompt == null)
        {
            GameObject go = new GameObject("InteractPrompt");
            prompt = go.AddComponent<TextMeshPro>();
            prompt.text = promptText;
            prompt.fontSize = promptSize;
            prompt.fontStyle = FontStyles.Bold;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.color = Color.white;
            prompt.outlineWidth = 0.25f;
            prompt.outlineColor = new Color32(0, 0, 0, 255);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sortingLayerName = "Characters"; mr.sortingOrder = 70; }
        }

        if (prompt != null)
        {
            prompt.gameObject.SetActive(visible);
            if (visible) prompt.transform.position = transform.position + Vector3.up * promptHeight;
        }
    }

    private void OnDestroy()
    {
        if (prompt != null) Destroy(prompt.gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}