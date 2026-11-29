using System.Collections.Generic;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private GameObject[] enemyPrefab;
    [SerializeField] private float spawnInterval = 2f;

    [Header("พื้นที่ spawn (แกน Y)")]
    [Tooltip("ให้ศัตรู spawn เฉพาะในแถบพื้น ไม่โผล่กลางฉากหลัง")]
    [SerializeField] private bool limitToGround = true;
    [Tooltip("Y ต่ำสุดของ pivot ตัวละคร (กลางตัว ไม่ใช่เท้า) เลือก object นี้ใน Scene view จะเห็นเส้นเขียว")]
    [SerializeField] private float groundMinY = -2.5f;
    [Tooltip("Y สูงสุดของ pivot ตัวละคร")]
    [SerializeField] private float groundMaxY = 2f;

    [Header("จำกัดจำนวน")]
    [Tooltip("จำนวนศัตรูที่มีบนฉากพร้อมกันสูงสุด (0 = ไม่จำกัด) หมาแนะนำ 4-6")]
    [SerializeField] private int maxActiveEnemies = 0;

    [Header("ตั้งค่าสีศัตรู")]
    [Tooltip("ใส่สีที่ต้องการให้สุ่มใน Inspector (ควรใส่ 2 สีขึ้นไป) ปล่อยว่าง = ไม่เปลี่ยนสี")]
    [SerializeField] private Color[] enemyColors;

    [Tooltip("ระยะห่างจากขอบจอออกไปด้านนอก (หน่วยเป็น World Unit)")]
    [SerializeField] private float spawnOffset = 1f;

    private Camera mainCamera;
    private int lastColorIndex = -1; // เก็บ Index สีล่าสุดเพื่อกันซ้ำ
    private float spawnTimer;
    private readonly List<GameObject> spawned = new List<GameObject>();

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("SpawnManager requires a camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        if (enemyPrefab == null || enemyPrefab.Length == 0)
        {
            Debug.LogError("SpawnManager requires at least one enemy prefab.", this);
            enabled = false;
            return;
        }

        if (spawnInterval <= 0f)
        {
            Debug.LogError("Spawn interval must be greater than zero.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnEnemyAtEdge();
        }
    }

    private void SpawnEnemyAtEdge()
    {
        if (maxActiveEnemies > 0)
        {
            spawned.RemoveAll(e => e == null);
            if (spawned.Count >= maxActiveEnemies) return;
        }

        // 1. สุ่มฝั่งซ้ายหรือขวา
        bool spawnLeft = Random.value < 0.5f;
        float viewportX = spawnLeft ? 0f : 1f;

        // 2. สุ่มความสูง: ในแถบพื้น หรือทั้งจอ (แบบเดิม)
        float viewportY = Random.Range(0.05f, 0.95f);

        // 3. แปลงพิกัดหน้าจอเป็น World Space
        float distanceFromCamera = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 spawnPosition = mainCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, distanceFromCamera));

        if (limitToGround)
        {
            float minY = Mathf.Min(groundMinY, groundMaxY);
            float maxY = Mathf.Max(groundMinY, groundMaxY);
            spawnPosition.y = Random.Range(minY, maxY);
        }

        // 4. ขยับออกนอกขอบจอ
        spawnPosition.x += spawnLeft ? -spawnOffset : spawnOffset;
        spawnPosition.z = 0f;

        // 5. สร้างศัตรู
        int enemyIndex = Random.Range(0, enemyPrefab.Length);
        GameObject spawnedEnemy = Instantiate(enemyPrefab[enemyIndex], spawnPosition, enemyPrefab[enemyIndex].transform.rotation);
        spawned.Add(spawnedEnemy);

        // 6. เปลี่ยนสีศัตรูแบบไม่ซ้ำตัวล่าสุด
        ApplyUniqueRandomColor(spawnedEnemy);

        // 7. ส่งทิศทางให้ EnemyMove (ถ้ามี — หมาใช้ DogAI จึงไม่ต้อง)
        if (spawnedEnemy.TryGetComponent<EnemyMove>(out EnemyMove enemyMove))
        {
            Vector2 dir = spawnLeft ? Vector2.right : Vector2.left;
            enemyMove.SetDirection(dir);
        }
    }

    private void ApplyUniqueRandomColor(GameObject enemy)
    {
        // เช็กว่ามีสีให้เลือกใน Array และตัวศัตรูมี SpriteRenderer
        if (enemyColors != null && enemyColors.Length > 0 && enemy.TryGetComponent<SpriteRenderer>(out SpriteRenderer sr))
        {
            int newColorIndex = Random.Range(0, enemyColors.Length);

            // ถ้ามีสีให้เลือกมากกว่า 1 สี และสุ่มได้ Index เดิม ให้สุ่มใหม่จนกว่าจะเปลี่ยน
            if (enemyColors.Length > 1)
            {
                while (newColorIndex == lastColorIndex)
                {
                    newColorIndex = Random.Range(0, enemyColors.Length);
                }
            }

            lastColorIndex = newColorIndex; // จำค่าสีล่าสุดไว้
            sr.color = enemyColors[newColorIndex];
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!limitToGround) return;

        // แถบสีเขียว = พื้นที่ที่ศัตรูจะ spawn (ดูใน Scene view ตอนเลือก SpawnManager)
        float minY = Mathf.Min(groundMinY, groundMaxY);
        float maxY = Mathf.Max(groundMinY, groundMaxY);
        Vector3 center = new Vector3(0f, (minY + maxY) * 0.5f, 0f);
        Vector3 size = new Vector3(40f, maxY - minY, 0f);

        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.12f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.9f);
        Gizmos.DrawWireCube(center, size);
    }
}