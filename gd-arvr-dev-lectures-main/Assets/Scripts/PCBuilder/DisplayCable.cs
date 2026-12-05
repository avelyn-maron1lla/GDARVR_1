using System.Collections.Generic;
using UnityEngine;

// A cable between a fixed end (the monitor's port, a PSU socket, the power strip) and a loose plug:
// a line that leaves both ends straight, runs through the route points (lying on the desk), and
// sags between the last of them and the plug. Drawn after the plug has moved.
[DefaultExecutionOrder(1010)]
[RequireComponent(typeof(LineRenderer))]
public class DisplayCable : MonoBehaviour
{
    [Tooltip("The fixed end (the monitor's port, a PSU socket), +z along the cable.")]
    public Transform monitorEnd;
    [Tooltip("At the back of the plug, +z along the cable.")]
    public Transform plugEnd;
    [Tooltip("Fixed points the cable runs through, from the monitor towards the plug.")]
    public Transform[] route = new Transform[0];
    [Tooltip("Metres the free end of the cable hangs down, before the room scale.")]
    public float sag = 0.06f;
    [Tooltip("Metres the cable runs straight out of each end, before the room scale.")]
    public float straight = 0.05f;
    [Tooltip("Line points between two route points.")]
    public int segments = 10;

    private LineRenderer line;
    private readonly List<Vector3> points = new List<Vector3>();
    private readonly List<Vector3> drawn = new List<Vector3>();

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
    }

    private void LateUpdate()
    {
        if (monitorEnd == null || plugEnd == null) return;
        // A plug that is not out yet (the PSU's cables before the PSU is in) has no cable either.
        line.enabled = plugEnd.gameObject.activeInHierarchy && monitorEnd.gameObject.activeInHierarchy;
        if (!line.enabled) return;
        float scale = transform.lossyScale.x;
        Vector3 a = monitorEnd.position, d = plugEnd.position;
        float reach = Mathf.Min(straight * scale, Vector3.Distance(a, d) * 0.4f);

        points.Clear();
        points.Add(a);
        points.Add(a + monitorEnd.forward * reach);
        foreach (var r in route) if (r != null) points.Add(r.position);
        points.Add(d + plugEnd.forward * reach);
        points.Add(d);

        // Catmull-Rom through the points; only the span that reaches the plug sags, and never below
        // the route (the desk), so a plug lying on the desk does not pull the cable through it.
        int sagSpan = points.Count - 3;
        float floor = float.MaxValue;
        foreach (var r in route) if (r != null) floor = Mathf.Min(floor, r.position.y);
        drawn.Clear();
        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Count - 1)];
            for (int s = 0; s < segments; s++)
            {
                float t = (float)s / segments;
                Vector3 p = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                if (i == sagSpan)
                {
                    p += Vector3.down * sag * scale * Mathf.Sin(Mathf.PI * t);
                    if (floor != float.MaxValue) p.y = Mathf.Max(p.y, Mathf.Min(floor, Mathf.Lerp(p1.y, p2.y, t)));
                }
                drawn.Add(p);
            }
        }
        drawn.Add(d);
        line.positionCount = drawn.Count;
        for (int i = 0; i < drawn.Count; i++) line.SetPosition(i, drawn[i]);
    }
}
