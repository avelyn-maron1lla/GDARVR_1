using System.Collections.Generic;
using UnityEngine;

// A screw that holds a part in the case. It appears sticking out of its hole once the part is
// installed, glowing teal, and the screwdriver tip drives it home (it spins down and stops glowing).
// The screw's up axis points out of the hole; its pose is the driven pose.
public class PCScrew : MonoBehaviour
{
    public static readonly List<PCScrew> All = new List<PCScrew>();

    public PCPart owner;
    public GameObject model;
    [Tooltip("How far a loose screw sticks out, in the bench's own units (metres).")]
    public float lift = 0.005f;
    public float driveSeconds = 0.6f;

    public bool IsDriven { get; private set; }
    public bool IsLoose => owner != null && owner.IsInstalled && !IsDriven;
    // The middle of the screw head, where the screwdriver tip goes.
    public Vector3 HeadPosition => transform.position + transform.up * 0.0015f * transform.lossyScale.y;

    private Vector3 home;
    private float driveStart = -1f;
    private Renderer[] renderers;
    private Material[] materials;
    private Color[] baseColors;
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        home = transform.localPosition;
        renderers = model.GetComponentsInChildren<Renderer>(true);
        var list = new List<Material>();
        foreach (var r in renderers) list.AddRange(r.materials);
        materials = list.ToArray();
        baseColors = new Color[materials.Length];
        for (int i = 0; i < materials.Length; i++) baseColors[i] = PCPart.GetColor(materials[i]);
    }

    private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    private void OnDisable() => All.Remove(this);

    public void Drive()
    {
        if (!IsLoose) return;
        IsDriven = true;
        driveStart = Time.time;
    }

    public void ResetScrew()
    {
        IsDriven = false;
        driveStart = -1f;
    }

    private void Update()
    {
        bool show = owner != null && owner.IsInstalled;
        if (!show && IsDriven) ResetScrew();
        if (model.activeSelf != show) model.SetActive(show);
        if (!show) return;

        // 0 = sticking out, 1 = driven home; two turns on the way in.
        float t = !IsDriven ? 0f : driveStart < 0f ? 1f : Mathf.Clamp01((Time.time - driveStart) / driveSeconds);
        Vector3 up = transform.localRotation * Vector3.up;
        transform.localPosition = home + up * lift * (1f - t);
        model.transform.localRotation = Quaternion.Euler(0, -720f * t, 0);

        // Loose screws pulse teal so they are easy to find.
        float glow = IsDriven ? 0f : 0.35f + 0.25f * Mathf.Sin(Time.time * 5f);
        for (int i = 0; i < materials.Length; i++)
        {
            var m = materials[i];
            PCPart.SetColor(m, Color.Lerp(baseColors[i], PCPart.Teal, IsDriven ? 0f : 0.5f));
            if (!m.HasProperty(EmissionId)) continue;
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionId, PCPart.Teal * glow);
        }
    }

    private void OnDestroy()
    {
        if (materials != null)
            foreach (var m in materials) Destroy(m);
    }
}
