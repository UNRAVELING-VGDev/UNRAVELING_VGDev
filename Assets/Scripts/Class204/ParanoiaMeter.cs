using UnityEngine;
using TMPro;

public class ParanoiaMeter : MonoBehaviour
{
    public float paranoiaLevel;
    public float maxParanoia = 200f;

    [Tooltip("Paranoia that drains away on its own each second. 0 = none.")]
    [Min(0f)] public float recoveryPerSecond = 0f;

    [Tooltip("Starts at the paranoia the last carry-over meter ended with (level 2 hallway and minigames).")]
    public bool carryOver = false;
    private static float carried;

    // dying or leaving to the main menu starts the next carry-over meter empty
    public static void ClearCarried() => carried = 0f;

    public TextMeshProUGUI paranoiaText;

    public ParanoiaUI paranoiaUI;

    public bool IsLocked { get; private set; } = false;

    public float Normalized => paranoiaLevel / maxParanoia;

    public bool IsMaxed => paranoiaLevel >= maxParanoia;

    void OnEnable()
    {
        LevelClock.onStageChange += OnStageChange;
    }

    void OnDisable()
    {
        LevelClock.onStageChange -= OnStageChange;
    }

    void Start()
    {
        if (carryOver) paranoiaLevel = carried;
        ParanoiaVFXFeature.SetTension(paranoiaLevel / maxParanoia);
        if (paranoiaUI != null) paranoiaUI.UpdateParanoiaUI();
    }

    void OnStageChange(int newStage)
    {
        if (newStage >= 4)
            IsLocked = true;
    }

    public void Add(float amount, bool ignoreLock = false)
    {
        if (IsLocked && amount > 0f && !ignoreLock) return;

        paranoiaLevel = Mathf.Clamp(paranoiaLevel + amount, 0f, maxParanoia);
        ParanoiaVFXFeature.SetTension(paranoiaLevel / maxParanoia);
        if (paranoiaUI != null) paranoiaUI.UpdateParanoiaUI();
    }

    // an enemy hit: fills the bar regardless of the lock and plays Clay's hurt sound
    public void Hurt(float amount)
    {
        if (IsMaxed) return;
        Add(amount, true);
        AudioManager.instance.playOneShot("clay_hurt");
    }

    void Update()
    {
        // a full bar stays full so the lose check always sees it
        if (recoveryPerSecond > 0f && paranoiaLevel > 0f && !IsMaxed)
            Add(-recoveryPerSecond * Time.deltaTime);

        if (paranoiaText != null)
            paranoiaText.text = "Paranoia: " + paranoiaLevel.ToString("F0");
    }

    private void OnDestroy()
    {
        if (carryOver) carried = IsMaxed ? 0f : paranoiaLevel;
        ParanoiaVFXFeature.SetTension(0f);
    }
}