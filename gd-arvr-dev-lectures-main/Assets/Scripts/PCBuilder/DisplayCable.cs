using System.Collections.Generic;
using UnityEngine;

// A cable between a fixed end (the monitor's port, a PSU socket, the power strip) and a loose plug:
// a round tube that leaves both ends straight, runs through the route points (lying on the desk or
// the case's tray), and sags between the last of them and the plug. Rebuilt after an end has moved.
[DefaultExecutionOrder(1010)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class DisplayCable : MonoBehaviour
{
    [Tooltip("The fixed end (the monitor's port, a PSU socket), +z along the cable.")]
    public Transform monitorEnd;
    [Tooltip("At the back of the plug, +z along the cable.")]
    public Transform plugEnd;
    [Tooltip("Fixed points the cable runs through, from the fixed end towards the plug.")]
    public Transform[] route = new Transform[0];
    [Tooltip("Metres the free end of the cable hangs down, before the room scale.")]
    public float sag = 0.06f;
    [Tooltip("Metres the cable runs straight out of each end, before the room scale.")]
    public float straight = 0.05f;
    [Tooltip("Cable radius in metres, before the room scale.")]
    public float radius = 0.003f;
    [Tooltip("Points between two route points.")]
    public int segments = 10;
    [Tooltip("Vertices around the tube.")]
    public int sides = 8;

    private MeshRenderer meshRenderer;
    private Mesh mesh;
    private readonly List<Vector3> points = new List<Vector3>();
    private readonly List<Vector3> drawn = new List<Vector3>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();
    private Vector3 lastA, lastD, lastAForward, lastDForward;
    private bool built;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        mesh = new Mesh { name = name };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void LateUpdate()
    {
        if (monitorEnd == null || plugEnd == null) return;
        // A plug that is not out yet (the PSU's cables before the PSU is in) has no cable either.
        meshRenderer.enabled = plugEnd.gameObject.activeInHierarchy && monitorEnd.gameObject.activeInHierarchy;
        if (!meshRenderer.enabled) return;
        Vector3 a = monitorEnd.position, d = plugEnd.position;
        if (built && a == lastA && d == lastD && monitorEnd.forward == lastAForward && plugEnd.forward == lastDForward) return;
        built = true;
        lastA = a; lastD = d; lastAForward = monitorEnd.forward; lastDForward = plugEnd.forward;
        Curve(a, d);
        Tube();
    }

    // The cable's centre line in world space.
    private void Curve(Vector3 a, Vector3 d)
    {
        float scale = transform.lossyScale.x;
        float reach = Mathf.Min(straight * scale, Vector3.Distance(a, d) * 0.4f);

        points.Clear();
        points.Add(a);
        points.Add(a + monitorEnd.forward * reach);
        int firstRoute = points.Count;
        foreach (var r in route) if (r != null) points.Add(r.position);
        int lastRoute = points.Count - 1;
        points.Add(d + plugEnd.forward * reach);
        points.Add(d);

        // Catmull-Rom through the points; only the span that reaches the plug sags. A span next to a
        // route point never goes below that point (lying on the desk, mat or tray): the curve
        // overshoots there when the ends are higher up, and a plug lying on the desk would pull the
        // sag through it. Each span takes its own route points' height, as the mat is above the desk.
        int sagSpan = points.Count - 3;
        drawn.Clear();
        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Count - 1)];
            float floor = float.MaxValue;
            if (i >= firstRoute && i <= lastRoute) floor = p1.y;
            if (i + 1 >= firstRoute && i + 1 <= lastRoute) floor = Mathf.Min(floor, p2.y);
            for (int s = 0; s < segments; s++)
            {
                float t = (float)s / segments;
                Vector3 p = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                if (i == sagSpan) p += Vector3.down * sag * scale * Mathf.Sin(Mathf.PI * t);
                if (floor != float.MaxValue) p.y = Mathf.Max(p.y, Mathf.Min(floor, Mathf.Lerp(p1.y, p2.y, t)));
                if (drawn.Count == 0 || (p - drawn[drawn.Count - 1]).sqrMagnitude > 1e-10f) drawn.Add(p);
            }
        }
        drawn.Add(d);
    }

    // A ring of `sides` vertices around each point, turned along the curve without twisting.
    private void Tube()
    {
        vertices.Clear();
        normals.Clear();
        triangles.Clear();
        int n = drawn.Count;
        if (n < 2) { mesh.Clear(); return; }
        Vector3 tangent = transform.InverseTransformDirection(drawn[1] - drawn[0]).normalized;
        Vector3 normal = Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = transform.InverseTransformPoint(drawn[i]);
            Vector3 next = i < n - 1 ? transform.InverseTransformPoint(drawn[i + 1]) : p;
            Vector3 previous = i > 0 ? transform.InverseTransformPoint(drawn[i - 1]) : p;
            Vector3 t = (next - previous).normalized;
            if (t.sqrMagnitude < 0.5f) t = tangent;
            normal = Quaternion.FromToRotation(tangent, t) * normal;
            tangent = t;
            Vector3 binormal = Vector3.Cross(tangent, normal);
            for (int s = 0; s < sides; s++)
            {
                float angle = 2f * Mathf.PI * s / sides;
                Vector3 dir = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                vertices.Add(p + dir * radius);
                normals.Add(dir);
            }
        }
        for (int i = 0; i < n - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, e = b + sides;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(e); triangles.Add(c);
            }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }
}
