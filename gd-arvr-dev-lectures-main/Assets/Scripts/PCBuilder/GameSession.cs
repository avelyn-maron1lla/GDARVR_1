using System;
using UnityEngine;

public enum GameMode { None, Story, Challenge, Leisure }

// The game mode and the player's settings. Story walks through the stages with every hint;
// Challenge times one stage with fewer hints (no slot glow, no step-by-step guide); Leisure lets
// the parts go in any order with no timer. Until a mode is picked on the start menu the parts
// cannot be picked up.
[DefaultExecutionOrder(1002)]
public class GameSession : MonoBehaviour
{
    public static GameSession Current { get; private set; }
    public static GameMode Mode { get; private set; } = GameMode.None;

    // Settings, kept between sessions.
    public static bool HintsSetting { get; private set; } = true;
    public static float EffectsVolume { get; private set; } = 1f;
    public static float MasterVolume => AudioListener.volume;

    // Rules the parts and stages read.
    public static bool Playing => Current == null || Mode != GameMode.None;
    public static bool ShowHints => HintsSetting && Mode != GameMode.Challenge;
    public static bool OrderRules => Mode != GameMode.Leisure;

    public static event Action Changed;

    [Tooltip("Stage 1 (motherboard), then Stage 2 (case).")]
    public PCBuildController[] stages;
    public StartMenu menu;

    public int ChallengeStage { get; private set; }
    public bool TimerRunning { get; private set; }
    public float Elapsed => TimerRunning ? Time.time - startTime : elapsed;

    private float startTime, elapsed;
    private string shownTime;

    const string MasterKey = "PCBuilder.MasterVolume", EffectsKey = "PCBuilder.EffectsVolume", HintsKey = "PCBuilder.Hints";

    private void Awake()
    {
        Current = this;
        Mode = GameMode.None;
        AudioListener.volume = PlayerPrefs.GetFloat(MasterKey, 1f);
        EffectsVolume = PlayerPrefs.GetFloat(EffectsKey, 1f);
        HintsSetting = PlayerPrefs.GetInt(HintsKey, 1) == 1;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void StartStory() => Begin(GameMode.Story, 0);
    public void StartChallenge(int stage) => Begin(GameMode.Challenge, stage);
    public void StartLeisure() => Begin(GameMode.Leisure, 0);

    private void Begin(GameMode mode, int challengeStage)
    {
        Mode = mode;
        ChallengeStage = challengeStage;
        if (menu != null) menu.Hide();
        stages[0].ResetBuild();
        // Stage 2 on its own starts with the motherboard already built.
        if (mode == GameMode.Challenge && challengeStage == 2) stages[0].CompleteInstantly();
        TimerRunning = mode == GameMode.Challenge;
        startTime = Time.time;
        elapsed = 0f;
        Changed?.Invoke();
        foreach (var stage in stages) stage.RefreshProgress();
    }

    // Back to the start menu from the phone: the clock stops and the parts stay put until a mode
    // is picked again (which resets the build).
    public void OpenMenu()
    {
        TimerRunning = false;
        Mode = GameMode.None;
        Changed?.Invoke();
        if (menu != null) menu.Show(menu.welcome);
    }

    private void Update()
    {
        if (TimerRunning && stages[ChallengeStage - 1].IsComplete) FinishChallenge();
        string text = Mode == GameMode.Challenge ? FormatTime(Elapsed) : "";
        if (text == shownTime) return;
        shownTime = text;
        foreach (var stage in stages)
            if (stage.inventory != null && stage.inventory.timer != null) stage.inventory.timer.text = text;
    }

    private void FinishChallenge()
    {
        elapsed = Time.time - startTime;
        TimerRunning = false;
        float best = BestTime(ChallengeStage);
        bool record = best <= 0f || elapsed < best;
        if (record) PlayerPrefs.SetFloat(BestKey(ChallengeStage), elapsed);
        PlayerPrefs.Save();
        Mode = GameMode.None;
        Changed?.Invoke();
        if (menu != null)
            menu.Show($"Stage {ChallengeStage} done in <b>{FormatTime(elapsed)}</b>" +
                      (record ? "  <color=#4CFF73>New best!</color>" : $"  (best {FormatTime(best)})"));
    }

    public static float BestTime(int stage) => PlayerPrefs.GetFloat(BestKey(stage), 0f);
    static string BestKey(int stage) => $"PCBuilder.BestStage{stage}";

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        return $"{minutes}:{seconds - minutes * 60f:00.0}";
    }

    public static void SetMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterKey, AudioListener.volume);
        Changed?.Invoke();
    }

    public static void SetEffectsVolume(float value)
    {
        EffectsVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
        Changed?.Invoke();
    }

    public static void SetHints(bool on)
    {
        HintsSetting = on;
        PlayerPrefs.SetInt(HintsKey, on ? 1 : 0);
        Changed?.Invoke();
        if (Current != null) foreach (var stage in Current.stages) stage.RefreshProgress();
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
