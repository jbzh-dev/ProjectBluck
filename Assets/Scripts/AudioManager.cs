using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ศูนย์กลางเสียงทั้งเกม (SFX + BGM)
/// ใช้งาน: สร้าง prefab ชื่อ "AudioManager" ไว้ที่ Assets/Resources/AudioManager.prefab (ใส่ component นี้ + ลากคลิปเสียง)
/// เกมจะโหลดมันเองอัตโนมัติทุกครั้งที่เริ่ม (เริ่มจากซีนไหนก็ได้) และค้างอยู่ข้ามซีน ไม่ต้องวางในซีน
/// คลิปไหนไม่ใส่ = เงียบ ไม่ error
///
/// BGM เลือกตามซีน: Title → title, CutsceneEnding → ending, GameOver → เงียบ, ซีนอื่น → normal
/// และสลับเป็น fighting เมื่อมีหมา/โจรอยู่ในฉาก (โจรสำคัญกว่าหมา) พร้อม crossfade
/// </summary>
public class AudioManager : MonoBehaviour
{
    public enum Combat { Dog, Thief }

    public static AudioManager Instance { get; private set; }

    [Header("SFX")]
    public AudioClip click;
    public AudioClip bark;
    public AudioClip bike;
    public AudioClip bikeCrash;
    [Tooltip("เสียงตัวอักษรตอนพิมพ์ข้อความ (สั้นๆ)")]
    public AudioClip textBlip;
    [Tooltip("เสียงเดิน (วนลูปตอนเดิน) ถ้าเป็นเสียงก้าวเดียว ให้ตัดให้ยาวเท่าจังหวะก้าว")]
    public AudioClip walk;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float walkVolume = 0.6f;
    [Range(0f, 1f)] public float textBlipVolume = 0.5f;
    [Tooltip("ติ๊ก = เล่นเสียงข้อความ 1 ครั้งต่อ 1 บรรทัด (ใช้เมื่อคลิปเป็นเสียงแจ้งเตือนยาวๆ ไม่ใช่เสียงติ๊กสั้นๆ)\nไม่ติ๊ก = เล่นทุกตัวอักษร")]
    public bool textSoundOncePerLine = false;
    [Tooltip("เสียงจักรยานเล่นนานสุดกี่วินาที (ถ้าคลิปยาว) และไม่เล่นซ้อนกัน")]
    public float bikeMaxSeconds = 4f;

    [Header("BGM")]
    public AudioClip bgmTitle;
    public AudioClip bgmNormal;
    public AudioClip bgmFightingDog;
    public AudioClip bgmFightingThief;
    public AudioClip bgmEnding;
    [Range(0f, 1f)] public float bgmVolume = 0.6f;
    [Tooltip("เวลา crossfade ระหว่างเพลง (วินาที)")]
    public float crossfadeTime = 1f;
    [Tooltip("ศัตรูหมดแล้วรอกี่วินาทีก่อนกลับเพลงปกติ (กันเพลงสลับไปมาถี่ๆ)")]
    public float combatReleaseDelay = 2.5f;

    [Header("ซีนพิเศษ")]
    public string[] titleScenes = { "Title" };
    public string[] endingScenes = { "CutsceneEnding" };
    [Tooltip("ซีนที่ไม่เล่น BGM")]
    public string[] silentScenes = { "GameOver" };

    private AudioSource sfxSource;
    private AudioSource blipSource;
    private AudioSource walkSource;
    private AudioSource bikeSource;
    private float bikeStopAt;
    private AudioSource bgmA;
    private AudioSource bgmB;
    private AudioSource bgmActive; // ตัวที่กำลัง fade เข้า/เล่นอยู่

    private AudioClip targetBgm;
    private int dogCount;
    private int thiefCount;
    private float combatHoldUntil;
    private Combat lastCombat = Combat.Dog;

    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private float lastBlipTime;

    // ───────── โหลดอัตโนมัติ ─────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;

        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab == null)
        {
            Debug.LogWarning("AudioManager: ไม่พบ Assets/Resources/AudioManager.prefab เกมจะไม่มีเสียง");
            return;
        }
        Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = CreateSource("SFX", false);
        blipSource = CreateSource("Blip", false);
        walkSource = CreateSource("Walk", true);
        bikeSource = CreateSource("Bike", false);
        bgmA = CreateSource("BGM_A", true);
        bgmB = CreateSource("BGM_B", true);
        bgmA.volume = bgmB.volume = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
        EvaluateBgm(SceneManager.GetActiveScene().name);
    }

    private AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // ทุกอย่างที่ผูกกับซีนเดิมหายไปแล้ว
        dogCount = 0;
        thiefCount = 0;
        combatHoldUntil = 0f;
        SetWalking(false);
        EvaluateBgm(scene.name);
    }

    // ───────── SFX (เรียกจากสคริปต์อื่น ปลอดภัยแม้ไม่มี AudioManager) ─────────

    public static void PlayClick() { if (Instance != null) Instance.PlaySfx(Instance.click, 0.05f); }
    public static void PlayBark() { if (Instance != null) Instance.PlaySfx(Instance.bark, 0.15f, true); }
    public static void PlayBike() { if (Instance != null) Instance.PlayBikeInternal(); }
    public static void PlayBikeCrash() { if (Instance != null) Instance.PlaySfx(Instance.bikeCrash, 0.2f); }

    /// <summary>เสียงพิมพ์ตัวอักษร เรียกทุกตัวอักษรที่โผล่ได้เลย (จำกัดความถี่ให้เอง)</summary>
    public static void PlayTextBlip()
    {
        if (Instance == null || Instance.textBlip == null) return;

        float now = Time.unscaledTime;
        float gap = now - Instance.lastBlipTime;
        Instance.lastBlipTime = now;

        if (Instance.textSoundOncePerLine)
        {
            if (gap < 0.4f) return; // ยังอยู่บรรทัดเดิม
        }
        else if (gap < 0.035f)
        {
            return;
        }

        Instance.blipSource.pitch = Random.Range(0.92f, 1.08f);
        Instance.blipSource.PlayOneShot(Instance.textBlip, Instance.textBlipVolume);
    }

    /// <summary>เปิด/ปิดเสียงเดินแบบวนลูป เรียกตอนเริ่ม/หยุดเดิน (pitch สูงขึ้นตอนวิ่ง)</summary>
    public static void SetWalking(bool walking, float pitch = 1f)
    {
        if (Instance == null) return;
        Instance.SetWalkingInternal(walking, pitch);
    }

    private void SetWalkingInternal(bool walking, float pitch)
    {
        if (walk == null || walkSource == null) return;

        if (walking)
        {
            walkSource.clip = walk;
            walkSource.volume = walkVolume;
            walkSource.pitch = pitch;
            if (!walkSource.isPlaying) walkSource.Play();
        }
        else if (walkSource.isPlaying)
        {
            walkSource.Stop();
        }
    }

    private void PlayBikeInternal()
    {
        if (bike == null || bikeSource.isPlaying) return;

        bikeSource.clip = bike;
        bikeSource.volume = sfxVolume;
        bikeSource.Play();
        bikeStopAt = Time.unscaledTime + Mathf.Max(0.5f, bikeMaxSeconds);
    }

    private void PlaySfx(AudioClip clip, float minGap, bool randomPitch = false)
    {
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(clip, out float last) && now - last < minGap) return;
        lastPlayed[clip] = now;

        sfxSource.pitch = randomPitch ? Random.Range(0.92f, 1.08f) : 1f;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    // ───────── BGM ─────────

    /// <summary>มีศัตรูเข้าฉาก → เพลง fighting (เรียกคู่กับ ExitCombat)</summary>
    public static void EnterCombat(Combat type)
    {
        if (Instance == null) return;
        if (type == Combat.Dog) Instance.dogCount++; else Instance.thiefCount++;
        Instance.lastCombat = type;
        Instance.EvaluateBgm(SceneManager.GetActiveScene().name);
    }

    public static void ExitCombat(Combat type)
    {
        if (Instance == null) return;
        if (type == Combat.Dog) Instance.dogCount = Mathf.Max(0, Instance.dogCount - 1);
        else Instance.thiefCount = Mathf.Max(0, Instance.thiefCount - 1);

        if (Instance.dogCount == 0 && Instance.thiefCount == 0)
        {
            // ค้างเพลง fighting ไว้สักพักก่อนกลับเพลงปกติ
            Instance.combatHoldUntil = Time.unscaledTime + Instance.combatReleaseDelay;
        }
    }

    private void Update()
    {
        // หมดเวลาค้างเพลง fighting → กลับเพลงปกติ
        if (combatHoldUntil > 0f && dogCount == 0 && thiefCount == 0 && Time.unscaledTime >= combatHoldUntil)
        {
            combatHoldUntil = 0f;
            EvaluateBgm(SceneManager.GetActiveScene().name);
        }

        if (bikeSource.isPlaying && Time.unscaledTime >= bikeStopAt) bikeSource.Stop();

        UpdateCrossfade();
    }

    private void EvaluateBgm(string sceneName)
    {
        AudioClip wanted;

        if (Contains(silentScenes, sceneName)) wanted = null;
        else if (Contains(titleScenes, sceneName)) wanted = bgmTitle;
        else if (Contains(endingScenes, sceneName)) wanted = bgmEnding;
        else
        {
            bool inCombat = dogCount > 0 || thiefCount > 0 || Time.unscaledTime < combatHoldUntil;
            if (!inCombat)
            {
                wanted = bgmNormal;
            }
            else if (thiefCount > 0)
            {
                wanted = bgmFightingThief;
            }
            else if (dogCount > 0)
            {
                wanted = bgmFightingDog;
            }
            else
            {
                // ช่วงค้างเพลง: ใช้เพลงของศัตรูตัวล่าสุด
                wanted = lastCombat == Combat.Thief ? bgmFightingThief : bgmFightingDog;
            }

            // ไม่ได้ใส่เพลง fighting → เล่นเพลงปกติต่อ
            if (wanted == null) wanted = bgmNormal;
        }

        SetBgm(wanted);
    }

    private void SetBgm(AudioClip clip)
    {
        if (clip == targetBgm) return; // เพลงเดิม เล่นต่อไม่เริ่มใหม่
        targetBgm = clip;

        if (clip == null)
        {
            bgmActive = null; // ทั้งสองตัวจะ fade ออก
            return;
        }

        AudioSource next = (bgmActive == bgmA) ? bgmB : bgmA;
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        bgmActive = next;
    }

    private void UpdateCrossfade()
    {
        float step = (crossfadeTime <= 0f ? 1f : Time.unscaledDeltaTime / crossfadeTime) * bgmVolume;

        FadeSource(bgmA, bgmActive == bgmA ? bgmVolume : 0f, step);
        FadeSource(bgmB, bgmActive == bgmB ? bgmVolume : 0f, step);
    }

    private static void FadeSource(AudioSource s, float target, float step)
    {
        if (!s.isPlaying) return;

        s.volume = Mathf.MoveTowards(s.volume, target, step);
        if (target <= 0f && s.volume <= 0.001f) s.Stop();
    }

    private static bool Contains(string[] list, string name)
    {
        if (list == null) return false;
        foreach (string s in list) if (s == name) return true;
        return false;
    }
}