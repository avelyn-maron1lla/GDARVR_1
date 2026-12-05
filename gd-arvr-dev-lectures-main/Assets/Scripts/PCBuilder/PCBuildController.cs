using UnityEngine;
using UnityEngine.Events;

// Runs the Stage 1 (motherboard) bench: shows part info, the fits / wrong-slot hints, the
// inventory checklist and the phone guide, and plays a sound for each event.
// The parts array is in the suggested build order; the phone points at the first missing one.
[DefaultExecutionOrder(1001)]
public class PCBuildController : MonoBehaviour
{
    public PCPart[] parts;
    public InfoPanel infoPanel;
    public HintPanel hintPanel;
    public InventoryPanel inventory;
    public PhoneGuide phone;
    [Range(0, 1)] public float volume = 0.6f;
    [TextArea] public string completeMessage =
        "You did it! Every part is on the board. Next up: moving it into the case. Grab any part if you want to try again.";

    public UnityEvent onBuildComplete;
    public bool IsComplete { get; private set; }

    private AudioClip selectClip, fitClip, wrongClip, installClip, removeClip, messageClip, completeClip;

    // Loose parts fall through the room's coarse furniture bounds and land on the real desk top.
    public const string PartLayer = "PC Part", RoomBoundsLayer = "Room Bounds";
    private float hideHintAt = -1f;

    private void Awake()
    {
        int partLayer = LayerMask.NameToLayer(PartLayer), boundsLayer = LayerMask.NameToLayer(RoomBoundsLayer);
        if (partLayer >= 0 && boundsLayer >= 0) Physics.IgnoreLayerCollision(partLayer, boundsLayer, true);
        const int rate = 44100;
        selectClip = Tones(rate, 0.07f, 0.35f, 880f);
        fitClip = Tones(rate, 0.09f, 0.4f, 660f, 990f);
        wrongClip = Buzz(rate, 0.28f, 0.35f, 150f);
        installClip = Tones(rate, 0.06f, 0.5f, 1320f, 1760f);
        removeClip = Tones(rate, 0.06f, 0.35f, 990f, 660f);
        messageClip = Tones(rate, 0.08f, 0.35f, 1200f, 0f, 1200f);
        completeClip = Tones(rate, 0.12f, 0.45f, 523.25f, 659.25f, 783.99f, 1046.5f);
    }

    private void OnEnable()
    {
        foreach (var part in parts)
        {
            part.PickedUp += OnPickedUp;
            part.Selected += OnSelected;
            part.Installed += OnInstalled;
            part.Removed += OnRemoved;
            part.AlignmentChanged += OnHintChanged;
            part.WrongSlotChanged += OnHintChanged;
            part.Returned += OnReturned;
        }
        if (phone != null) phone.MessageChanged += OnPhoneMessage;
    }

    private void OnDisable()
    {
        foreach (var part in parts)
        {
            part.PickedUp -= OnPickedUp;
            part.Selected -= OnSelected;
            part.Installed -= OnInstalled;
            part.Removed -= OnRemoved;
            part.AlignmentChanged -= OnHintChanged;
            part.WrongSlotChanged -= OnHintChanged;
            part.Returned -= OnReturned;
        }
        if (phone != null) phone.MessageChanged -= OnPhoneMessage;
    }

    private void Start() => RefreshProgress();

    private void LateUpdate()
    {
        if (infoPanel != null) infoPanel.Refresh();
        if (hideHintAt > 0f && Time.time > hideHintAt)
        {
            hideHintAt = -1f;
            if (hintPanel != null) hintPanel.Hide();
        }
    }

    private void OnReturned(PCPart part)
    {
        Play(messageClip, part.transform.position);
        if (hintPanel == null) return;
        hintPanel.Show(part.transform, $"The {part.partName} fell off the desk, so it is back on the mat.", PCPart.Teal);
        hideHintAt = Time.time + 2.5f;
    }

    // Shows a part's information. From the inventory it also highlights the part on the bench.
    public void ShowPart(PCPart part, bool fromInventory = false)
    {
        if (infoPanel != null) infoPanel.Show(part);
        if (fromInventory) part.Flash();
        Play(selectClip, part.transform.position);
    }

    public void ResetBuild()
    {
        foreach (var part in parts) part.ResetToStart();
        if (hintPanel != null) hintPanel.Hide();
        RefreshProgress();
    }

    private void OnPickedUp(PCPart part)
    {
        if (infoPanel != null) infoPanel.Show(part);
        Play(selectClip, part.transform.position);
    }

    private void OnSelected(PCPart part) => ShowPart(part);

    private void OnHintChanged(PCPart part)
    {
        if (hintPanel == null || !part.IsHeld) return;
        hideHintAt = -1f;
        if (part.IsAligned)
        {
            hintPanel.Show(part.transform, $"Fits! Let go to install the {part.partName}.", PCPart.Green);
            Play(fitClip, part.transform.position);
        }
        else if (part.WrongSlotOwner != null)
        {
            hintPanel.Show(part.transform,
                $"Wrong slot: that one is for the {part.WrongSlotOwner.partName}. Look for the teal slot.", PCPart.Red);
            Play(wrongClip, part.transform.position);
        }
        else hintPanel.Hide();
    }

    private void OnInstalled(PCPart part)
    {
        if (hintPanel != null) hintPanel.Hide();
        Play(installClip, part.transform.position);
        RefreshProgress();
    }

    private void OnRemoved(PCPart part)
    {
        Play(removeClip, part.transform.position);
        RefreshProgress();
    }

    private void OnPhoneMessage()
    {
        if (phone != null) Play(messageClip, phone.transform.position);
    }

    private void RefreshProgress()
    {
        if (inventory != null) inventory.Refresh();
        PCPart next = null;
        foreach (var part in parts)
            if (!part.IsInstalled) { next = part; break; }
        bool complete = next == null;
        if (phone != null) phone.SetObjective(complete ? completeMessage : next.guideHint);
        if (complete && !IsComplete)
        {
            Play(completeClip, transform.position);
            onBuildComplete?.Invoke();
        }
        IsComplete = complete;
    }

    private void Play(AudioClip clip, Vector3 at)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume);
    }

    // Short sine notes one after another (0 Hz is a rest), with a quick fade on each note.
    private static AudioClip Tones(int rate, float noteLength, float level, params float[] notes)
    {
        int perNote = Mathf.CeilToInt(rate * noteLength);
        var data = new float[perNote * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / rate;
                float envelope = Mathf.Min(1f, i / (rate * 0.005f)) * (1f - (float)i / perNote);
                data[n * perNote + i] = notes[n] <= 0 ? 0 : Mathf.Sin(2 * Mathf.PI * notes[n] * t) * envelope * level;
            }
        var clip = AudioClip.Create("PCBench Tone", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // A low, rough tone for mistakes.
    private static AudioClip Buzz(int rate, float length, float level, float frequency)
    {
        int count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            float wave = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * frequency * t)) * 0.6f + Mathf.Sin(2 * Mathf.PI * frequency * 1.5f * t) * 0.4f;
            data[i] = wave * level * (1f - (float)i / count);
        }
        var clip = AudioClip.Create("PCBench Buzz", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
