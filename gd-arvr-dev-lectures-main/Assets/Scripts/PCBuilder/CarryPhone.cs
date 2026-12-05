using Oculus.Interaction;
using UnityEngine;

// The player's phone: picked up and carried like a part (but it is not one, so it can be used
// while the start menu is up). Its screen shows the guide, the catalogue and the settings.
// Dropped somewhere other than a work area, it goes back to where it started.
public class CarryPhone : MonoBehaviour
{
    [Tooltip("Work areas the phone may lie on.")]
    public Transform[] restAreas;
    [Tooltip("Seconds it may lie elsewhere before it goes back.")]
    public float returnDelay = 1.5f;

    private Rigidbody body;
    private Grabbable grabbable;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float extraGravity, offTime;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grabbable = GetComponent<Grabbable>();
        startPosition = transform.position;
        startRotation = transform.rotation;
        if (transform.parent != null) extraGravity = Mathf.Max(0f, transform.parent.lossyScale.x - 1f);
    }

    private void FixedUpdate()
    {
        if (!body.isKinematic && extraGravity > 0f) body.AddForce(Physics.gravity * extraGravity, ForceMode.Acceleration);
    }

    private void LateUpdate()
    {
        bool held = grabbable != null && grabbable.GrabPoints.Count > 0;
        bool onArea = held;
        if (!onArea && restAreas != null)
            foreach (var area in restAreas)
                if (area != null && OnArea(area)) { onArea = true; break; }
        offTime = onArea ? 0f : offTime + Time.deltaTime;
        if (offTime < returnDelay) return;
        offTime = 0f;
        transform.SetPositionAndRotation(startPosition, startRotation);
        body.position = startPosition;
        body.rotation = startRotation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private bool OnArea(Transform area)
    {
        Vector3 local = area.InverseTransformPoint(transform.position);
        return local.y >= -0.04f && Mathf.Abs(local.x) <= 1.2f && Mathf.Abs(local.z) <= 0.9f;
    }
}
