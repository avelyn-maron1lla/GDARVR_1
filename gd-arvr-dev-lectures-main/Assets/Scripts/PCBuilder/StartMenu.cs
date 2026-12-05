using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The start menu: a panel that appears in front of the player when the game opens, and again
// with the time when a challenge is done. Picks the mode; the parts stay put until one is picked.
public class StartMenu : MonoBehaviour
{
    public GameSession session;
    public GameObject content;
    public TMP_Text message;
    public Button storyButton, challenge1Button, challenge2Button, leisureButton, settingsButton, exitButton;
    public SettingsPanel settings;
    public TMP_Text challenge1Label, challenge2Label;
    [Tooltip("Metres in front of the player's eyes, before the room scale.")]
    public float distance = 0.5f;
    [Tooltip("Metres below eye height, before the room scale.")]
    public float drop = 0.12f;
    [Tooltip("Seconds to wait at start for the player to be turned to the bench.")]
    public float startDelay = 0.8f;

    [TextArea] public string welcome = "Pick a mode.";

    private void Awake()
    {
        storyButton.onClick.AddListener(session.StartStory);
        challenge1Button.onClick.AddListener(() => session.StartChallenge(1));
        challenge2Button.onClick.AddListener(() => session.StartChallenge(2));
        leisureButton.onClick.AddListener(session.StartLeisure);
        settingsButton.onClick.AddListener(settings.Open);
        exitButton.onClick.AddListener(GameSession.Quit);
        content.SetActive(false);
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(startDelay);
        if (GameSession.Mode == GameMode.None) Show(welcome);
    }

    public void Show(string text)
    {
        message.text = text;
        challenge1Label.text = ChallengeLabel(1);
        challenge2Label.text = ChallengeLabel(2);
        if (settings != null && settings.IsOpen) settings.Close();
        PlaceInFront(transform, distance, drop);
        content.SetActive(true);
    }

    public void Hide() => content.SetActive(false);

    static string ChallengeLabel(int stage)
    {
        float best = GameSession.BestTime(stage);
        return $"Challenge: Stage {stage}" + (best > 0f ? $"  <size=70%>best {GameSession.FormatTime(best)}</size>" : "");
    }

    // Puts a panel `distance` in front of the player's eyes and `drop` below them (metres before the
    // room scale), facing the player, level.
    public static void PlaceInFront(Transform panel, float distance, float drop)
    {
        var rig = FindAnyObjectByType<OVRCameraRig>();
        Transform head = rig != null ? rig.centerEyeAnchor : Camera.main != null ? Camera.main.transform : null;
        if (head == null) return;
        float scale = panel.parent != null ? panel.parent.lossyScale.y : 1f;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();
        panel.position = head.position + forward * distance * scale + Vector3.down * drop * scale;
        panel.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }
}
