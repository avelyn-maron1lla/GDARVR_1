using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small spatial panel above the held part: green when it fits its slot, red when it is
// against a slot meant for another part (the spec's spatial confirm / error panels).
public class HintPanel : MonoBehaviour
{
    public GameObject content;
    public Image background;
    public TMP_Text label;
    [Tooltip("Height above the part, in the bench's own units.")]
    public float lift = 0.12f;

    private Transform follow;
    private Transform head;

    private void Awake() => Hide();

    public void Show(Transform part, string text, Color color)
    {
        follow = part;
        label.text = text;
        background.color = new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 0.85f);
        label.color = Color.Lerp(color, Color.white, 0.5f);
        content.SetActive(true);
        LateUpdate();
    }

    public void Hide()
    {
        follow = null;
        if (content != null) content.SetActive(false);
    }

    private void LateUpdate()
    {
        if (follow == null) return;
        if (head == null)
        {
            var rig = FindAnyObjectByType<OVRCameraRig>();
            head = rig != null ? rig.centerEyeAnchor : Camera.main != null ? Camera.main.transform : null;
        }
        float scale = transform.parent != null ? transform.parent.lossyScale.y : 1f;
        transform.position = follow.position + Vector3.up * lift * scale;
        if (head != null)
        {
            Vector3 away = transform.position - head.position;
            away.y = 0;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
