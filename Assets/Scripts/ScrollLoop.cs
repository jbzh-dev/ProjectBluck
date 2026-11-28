using UnityEngine;

public class ScrollLoop : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        [Tooltip("สำเนาของภาพเดียวกัน อันแรกคือต้นแบบ (scale/Y ของอันอื่นจะถูกปรับให้เท่าอันนี้)")]
        public SpriteRenderer[] tiles;

        [Tooltip("1 = เร็วเท่าพื้น, น้อยกว่า 1 = ไกลกว่า (parallax)")]
        [Range(0f, 2f)] public float speedMultiplier = 1f;
    }

    [Tooltip("ใส่ 5 ให้เท่ากับ moveSpeed ของ PlayerController จะได้เดินเหมือนใน level")]
    [SerializeField] private float scrollSpeed = 5f;
    [SerializeField] private bool scrolling = true;
    [SerializeField] private bool autoArrange = true;
    [SerializeField] private Layer[] layers;

    /// <summary>ความเร็วพื้นปัจจุบัน (0 ถ้าหยุด) ใช้ให้ศัตรูเลื่อนมาพร้อมฉาก</summary>
    public float CurrentSpeed => scrolling ? scrollSpeed : 0f;

    public void SetScrolling(bool value)
    {
        scrolling = value;
    }

    private void Start()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("ScrollLoop requires a camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        float screenWidth = cam.orthographicSize * 2f * cam.aspect;
        float leftEdge = GetLeftEdge(cam);

        for (int i = 0; i < layers.Length; i++)
        {
            Layer layer = layers[i];
            if (layer == null || layer.tiles == null || layer.tiles.Length == 0 || layer.tiles[0] == null)
            {
                Debug.LogWarning($"ScrollLoop layer {i} is empty.", this);
                continue;
            }

            SpriteRenderer first = layer.tiles[0];

            if (autoArrange)
            {
                // ชิดขอบซ้ายของจอ
                float shift = leftEdge - first.bounds.min.x;
                first.transform.position += Vector3.right * shift;

                float w = first.bounds.size.x;
                Vector3 firstPos = first.transform.position;

                for (int j = 1; j < layer.tiles.Length; j++)
                {
                    SpriteRenderer tile = layer.tiles[j];
                    if (tile == null) continue;

                    tile.transform.localScale = first.transform.localScale;
                    tile.transform.position = new Vector3(
                        firstPos.x + w * j,
                        firstPos.y,
                        tile.transform.position.z);
                }
            }

            float tileWidth = first.bounds.size.x;
            int count = layer.tiles.Length;
            int needed = Mathf.CeilToInt(screenWidth / tileWidth) + 1;

            string msg = $"ScrollLoop layer {i} ({first.name}): tile width = {tileWidth:F2}, " +
                         $"screen width = {screenWidth:F2}, tiles = {count}, need at least {needed}";

            if (count < needed) Debug.LogWarning(msg + "  <-- เพิ่มสำเนาอีก!", this);
            else Debug.Log(msg, this);
        }
    }

    private void Update()
    {
        if (!scrolling || layers == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        float leftEdge = GetLeftEdge(cam);

        foreach (Layer layer in layers)
        {
            if (layer == null || layer.tiles == null || layer.tiles.Length == 0 || layer.tiles[0] == null) continue;

            float tileWidth = layer.tiles[0].bounds.size.x;
            float totalWidth = tileWidth * layer.tiles.Length;
            float dx = scrollSpeed * layer.speedMultiplier * Time.deltaTime;

            foreach (SpriteRenderer tile in layer.tiles)
            {
                if (tile == null) continue;

                tile.transform.position += Vector3.left * dx;

                // ขอบขวาพ้นขอบซ้ายของจอแล้ว → ย้ายไปต่อท้ายสุดทางขวา
                if (tile.bounds.max.x < leftEdge)
                {
                    tile.transform.position += Vector3.right * totalWidth;
                }
            }
        }
    }

    private static float GetLeftEdge(Camera cam)
    {
        return cam.transform.position.x - cam.orthographicSize * cam.aspect;
    }
}