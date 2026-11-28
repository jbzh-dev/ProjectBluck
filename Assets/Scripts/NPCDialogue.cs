using UnityEngine;

[CreateAssetMenu(fileName = "New NPC Dialogue", menuName = "NPC Dialogue")]
public class NPCDialogue : ScriptableObject
{
    [System.Serializable]
    public class Speaker
    {
        public string name = "Speaker";
        [Tooltip("สีของชื่อและข้อความตอนคนนี้พูด")]
        public Color color = Color.white;
    }

    [System.Serializable]
    public class DialogueLine
    {
        [Tooltip("0 = Speaker แรกใน list Speakers, 1 = Speaker ที่สอง, ...")]
        public int speakerIndex;
        [TextArea(1, 4)] public string text;
        [Tooltip("เลื่อนไปบรรทัดถัดไปเองโดยไม่ต้องกด E")]
        public bool autoProgress;
    }

    [Header("Conversation (สองคนขึ้นไป)")]
    public Speaker[] speakers =
    {
        new Speaker { name = "Player", color = Color.white },
        new Speaker { name = "NPC",    color = new Color(1f, 0.85f, 0.3f) },
    };
    public DialogueLine[] lines;

    [Header("Timing / Voice")]
    public float autoProgressDelay = 1.5f;
    public float typingSpeed = 0.05f;
    public AudioClip voiceSound;
    public float voicePitch = 1f;

    [Header("Legacy (ฟิลด์เดิม ใช้เมื่อ Lines ว่างเท่านั้น)")]
    public string npcName;
    public Sprite npcPortrait;
    public string[] dialogueLines;
    public bool[] autoProgressLines;

    public int LineCount
    {
        get
        {
            if (lines != null && lines.Length > 0) return lines.Length;
            return dialogueLines != null ? dialogueLines.Length : 0;
        }
    }

    public bool TryGetLine(int index, out string speakerName, out Color color, out string text, out bool autoProgress)
    {
        speakerName = "";
        color = Color.white;
        text = "";
        autoProgress = false;

        if (index < 0 || index >= LineCount) return false;

        // แบบใหม่: หลายคนคุยกัน
        if (lines != null && lines.Length > 0)
        {
            DialogueLine line = lines[index];
            text = line.text;
            autoProgress = line.autoProgress;

            if (speakers != null && line.speakerIndex >= 0 && line.speakerIndex < speakers.Length)
            {
                speakerName = speakers[line.speakerIndex].name;
                color = speakers[line.speakerIndex].color;
            }
            return true;
        }

        // แบบเดิม: NPC พูดคนเดียว
        speakerName = npcName;
        text = dialogueLines[index];
        autoProgress = autoProgressLines != null
                       && index < autoProgressLines.Length
                       && autoProgressLines[index];
        return true;
    }
}