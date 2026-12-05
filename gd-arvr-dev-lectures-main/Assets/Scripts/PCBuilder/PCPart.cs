using System;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

// A PC component on the bench. It is picked up like any grabbable (hand or controller grip),
// highlights teal when pointed at or held, green when lined up with one of its slots and red
// near a slot meant for another part. Letting go while lined up installs it.
// Run after the SDK's grab updates so snapping wins on the release frame.
[DefaultExecutionOrder(1000)]
public class PCPart : MonoBehaviour
{
    public static readonly List<PCPart> All = new List<PCPart>();

    [Header("Info panel")]
    public string partName = "Part";
    public string fullName;
    public string company;
    [TextArea] public string specs;
    [TextArea] public string functions;
    [TextArea] public string connections;
    [Tooltip("Shown on the phone when this is the next part to install.")]
    [TextArea] public string guideHint;
    public Texture2D preview;

    [Header("Installation")]
    [Tooltip("Poses the part can be installed at, e.g. both DIMM slots for a RAM stick.")]
    public Transform[] sockets;
    [Tooltip("Slot renderers that light up, one per socket.")]
    public Renderer[] socketIndicators;
    public float snapDistance = 0.06f;
    public float snapAngle = 30f;

    public Transform InstalledSocket { get; private set; }
    public bool IsInstalled => InstalledSocket != null;
    public bool IsHeld { get; private set; }
    public bool IsHovered { get; private set; }
    public Transform AlignedSocket { get; private set; }
    public bool IsAligned => AlignedSocket != null;
    // The part whose slot this one is being held against, if it is the wrong slot.
    public PCPart WrongSlotOwner { get; private set; }

    public event Action<PCPart> PickedUp, Selected, Installed, Removed, AlignmentChanged, WrongSlotChanged;

    public static readonly Color Teal = new Color(0.1f, 0.8f, 0.8f);
    public static readonly Color Green = new Color(0.25f, 0.95f, 0.4f);
    public static readonly Color Red = new Color(1f, 0.25f, 0.2f);
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    static readonly Dictionary<Renderer, Color> SlotColors = new Dictionary<Renderer, Color>();

    private Grabbable grabbable;
    private RayInteractable ray;
    private readonly List<IInteractableView> views = new List<IInteractableView>();
    private Material[] materials;
    private Color[] baseColors;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool wasHeld, wasRaySelected;
    private Color? shownTint;
    private bool slotsLit;
    private float flashUntil;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    private void OnEnable()
    {
        // OnEnable runs again after a Play Mode script reload; Awake does not.
        if (!All.Contains(this)) All.Add(this);
        grabbable = GetComponent<Grabbable>();
        ray = GetComponent<RayInteractable>();
        views.Clear();
        foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
            if (behaviour is IInteractableView view) views.Add(view);
        if (grabbable == null || sockets == null || sockets.Length == 0)
        {
            Debug.LogError($"{name}: PCPart needs a Grabbable and at least one socket.", this);
            enabled = false;
            return;
        }
        if (materials == null)
        {
            // Instance this part's materials so the shared assets are never modified.
            var list = new List<Material>();
            foreach (var r in GetComponentsInChildren<Renderer>())
                list.AddRange(r.materials);
            materials = list.ToArray();
            baseColors = new Color[materials.Length];
            for (int i = 0; i < materials.Length; i++) baseColors[i] = GetColor(materials[i]);
        }
        shownTint = null;
    }

    private void OnDisable()
    {
        All.Remove(this);
        SetTint(null);
        LightSlots(false);
    }

    public static bool Fits(Vector3 position, Quaternion rotation, Vector3 target, Quaternion orientation,
        float distance, float angle) => Vector3.Distance(position, target) <= distance
            && Quaternion.Angle(rotation, orientation) <= angle;

    public static bool IsOccupied(Transform socket)
    {
        foreach (var part in All)
            if (part.InstalledSocket == socket) return true;
        return false;
    }

    private void LateUpdate()
    {
        IsHeld = grabbable.GrabPoints.Count > 0;
        bool raySelected = ray != null && ray.State == InteractableState.Select;
        IsHovered = false;
        foreach (var view in views)
            if (view.State == InteractableState.Hover || view.State == InteractableState.Select) { IsHovered = true; break; }

        if (IsHeld && !wasHeld)
        {
            if (IsInstalled)
            {
                InstalledSocket = null;
                Removed?.Invoke(this);
            }
            PickedUp?.Invoke(this);
        }
        if (raySelected && !wasRaySelected) Selected?.Invoke(this);

        // Closest free slot this part lines up with. snapDistance is in the bench's own units.
        Transform aligned = null;
        float best = float.MaxValue;
        foreach (var socket in sockets)
        {
            if (socket != InstalledSocket && IsOccupied(socket)) continue;
            float d = Vector3.Distance(transform.position, socket.position);
            if (d < best && Fits(transform.position, transform.rotation, socket.position, socket.rotation,
                    snapDistance * socket.lossyScale.x, snapAngle))
            {
                best = d;
                aligned = socket;
            }
        }
        if (aligned != AlignedSocket)
        {
            AlignedSocket = aligned;
            if (IsHeld) AlignmentChanged?.Invoke(this);
        }

        PCPart wrong = null;
        if (IsHeld && aligned == null)
            foreach (var other in All)
            {
                if (other == this) continue;
                foreach (var socket in other.sockets)
                    if (Array.IndexOf(sockets, socket) < 0 && Vector3.Distance(transform.position, socket.position) < snapDistance * 1.2f * socket.lossyScale.x)
                        wrong = other;
            }
        if (wrong != WrongSlotOwner)
        {
            WrongSlotOwner = wrong;
            WrongSlotChanged?.Invoke(this);
        }

        if (wasHeld && !IsHeld && aligned != null) Install(aligned);

        Color? tint = null;
        if (IsHeld) tint = IsAligned ? Green : WrongSlotOwner != null ? Red : Teal;
        else if (IsHovered || raySelected || Time.time < flashUntil) tint = Teal;
        SetTint(tint);
        LightSlots(IsHeld || IsHovered || raySelected || Time.time < flashUntil);

        wasHeld = IsHeld;
        wasRaySelected = raySelected;
    }

    // Snaps the part into a socket (the first free one if none is given).
    public void Install(Transform socket = null)
    {
        if (socket == null)
            foreach (var s in sockets)
                if (!IsOccupied(s)) { socket = s; break; }
        if (socket == null) return;
        InstalledSocket = socket;
        AlignedSocket = null;
        transform.SetPositionAndRotation(socket.position, socket.rotation);
        Installed?.Invoke(this);
    }

    // Puts the part back where it started, uninstalled.
    public void ResetToStart()
    {
        bool was = IsInstalled;
        InstalledSocket = null;
        transform.SetPositionAndRotation(startPosition, startRotation);
        if (was) Removed?.Invoke(this);
    }

    // Briefly highlights the part and its slots, e.g. when it is picked in the inventory.
    public void Flash(float seconds = 2f) => flashUntil = Time.time + seconds;

    private void SetTint(Color? tint)
    {
        if (tint == shownTint) return;
        shownTint = tint;
        for (int i = 0; i < materials.Length; i++)
        {
            var m = materials[i];
            SetColor(m, tint.HasValue ? Color.Lerp(baseColors[i], tint.Value, 0.55f) : baseColors[i]);
            if (!m.HasProperty(EmissionId)) continue;
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionId, tint.HasValue ? tint.Value * 0.6f : Color.black);
        }
    }

    // Lights this part's free slots teal and the one it lines up with green.
    private void LightSlots(bool on)
    {
        if (!on && !slotsLit) return;
        slotsLit = on;
        if (socketIndicators == null) return;
        for (int i = 0; i < socketIndicators.Length && i < sockets.Length; i++)
        {
            var r = socketIndicators[i];
            if (r == null) continue;
            if (!SlotColors.ContainsKey(r)) SlotColors[r] = GetColor(r.sharedMaterial);
            var m = r.material;
            bool lit = on && (sockets[i] == AlignedSocket || !IsOccupied(sockets[i]));
            Color c = !lit ? SlotColors[r] : sockets[i] == AlignedSocket ? Green : Teal;
            SetColor(m, c);
            if (!m.HasProperty(EmissionId)) continue;
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionId, lit ? c * 0.7f : Color.black);
        }
    }

    static Color GetColor(Material m) =>
        m == null ? Color.white : m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;

    static void SetColor(Material m, Color c)
    {
        if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
        else if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
    }

    private void OnDestroy()
    {
        if (materials != null)
            foreach (var m in materials) Destroy(m);
    }
}
