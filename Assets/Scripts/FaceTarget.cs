using UnityEngine;

/// <summary>
/// ทำให้สไปรต์หันหน้าเข้าหาเป้าหมาย (เช่น โจรหันหาผู้เล่นใน Cutscene3)
/// วางบน object ที่มี SpriteRenderer แล้วลากผู้เล่นใส่ช่อง Target
/// ถ้ารันแล้วหันผิดด้าน (หันหลังให้เป้าหมาย) ให้สลับติ๊ก Sprite Faces Right
/// </summary>
public class FaceTarget : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("ติ๊กถ้าภาพต้นฉบับของตัวละครนี้หันไปทางขวา")]
    [SerializeField] private bool spriteFacesRight = false;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("ห่างกันแนวนอนน้อยกว่านี้จะไม่เปลี่ยนทิศ (กันกระตุก)")]
    [SerializeField] private float deadZone = 0.05f;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null) return;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            target = player.transform;
        }

        float dx = target.position.x - transform.position.x;
        if (Mathf.Abs(dx) < deadZone) return;

        bool targetIsRight = dx > 0f;
        spriteRenderer.flipX = spriteFacesRight ? !targetIsRight : targetIsRight;
    }
}