using UnityEditor;
using UnityEngine;

// Play Mode helpers for testing the PC bench without a headset.
public static class PCBenchDebug
{
    // The Stage 1 controller: the one with no stage before it.
    static PCBuildController FirstStage()
    {
        foreach (var controller in Object.FindObjectsByType<PCBuildController>(FindObjectsInactive.Exclude))
            if (controller.previousStage == null) return controller;
        return null;
    }

    // Installs the next part, or tightens its screws, going through the stages in order.
    [MenuItem("VR PC Builder/Debug/Install Next Part")]
    static void InstallNext()
    {
        for (var stage = FirstStage(); stage != null; stage = stage.nextStage)
            if (stage.DebugAdvance())
            {
                Debug.Log($"PC bench debug: advanced {stage.name}");
                return;
            }
        Debug.Log("PC bench debug: every part is already installed.");
    }

    [MenuItem("VR PC Builder/Debug/Reset Build")]
    static void ResetBuild()
    {
        var first = FirstStage();
        if (first != null) first.ResetBuild();
    }

    [MenuItem("VR PC Builder/Debug/Show Info for Next Part")]
    static void ShowInfoNext()
    {
        for (var controller = FirstStage(); controller != null; controller = controller.nextStage)
            foreach (var part in controller.parts)
                if (part != null && !part.IsInstalled)
                {
                    controller.ShowPart(part, true);
                    return;
                }
    }

    // Renders the bench from roughly where the player stands to Logs/bench_view_*.png.
    [MenuItem("VR PC Builder/Debug/Capture Bench Views")]
    static void CaptureViews()
    {
        var first = FirstStage();
        if (first == null) return;
        var root = first.transform;
        Capture(root, "front", new Vector3(0, 0.8f, -0.75f), new Vector3(0, 0.15f, 0.05f), 75);
        Capture(root, "left", new Vector3(-0.45f, 0.7f, -0.6f), new Vector3(-0.45f, 0.2f, 0f), 60);
        Capture(root, "right", new Vector3(0.45f, 0.7f, -0.6f), new Vector3(0.5f, 0.2f, 0f), 60);
        Capture(root, "mat", new Vector3(-0.1f, 0.55f, -0.4f), new Vector3(-0.05f, 0f, 0f), 55);
        if (first.nextStage != null)
        {
            var area = first.nextStage.transform;
            Capture(area, "case_front", new Vector3(0, 0.75f, -0.75f), new Vector3(0, 0.15f, 0.05f), 75);
            Capture(area, "case_top", new Vector3(0, 0.55f, -0.3f), new Vector3(0, 0.05f, 0.02f), 55);
        }
        Debug.Log("PC_CAPTURE_DONE");
    }

    static void Capture(Transform root, string name, Vector3 eye, Vector3 target, float fov)
    {
        var go = new GameObject("Capture Camera");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        go.transform.position = root.TransformPoint(eye);
        go.transform.LookAt(root.TransformPoint(target));
        var rt = new RenderTexture(1280, 800, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes($"Logs/bench_view_{name}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
    }

    // Lists every interactable on each part that is not idle, and the interactors involved.
    [MenuItem("VR PC Builder/Debug/Log Part Interaction State")]
    static void LogState()
    {
        var log = new System.Text.StringBuilder("PC bench debug: interaction state\n");
        foreach (var part in Object.FindObjectsByType<PCPart>(FindObjectsInactive.Exclude))
        {
            log.Append($"{part.partName}: held={part.IsHeld} hovered={part.IsHovered} installed={part.IsInstalled}\n");
            foreach (var behaviour in part.GetComponentsInChildren<MonoBehaviour>())
            {
                if (!(behaviour is Oculus.Interaction.IInteractableView view)) continue;
                if (view.State == Oculus.Interaction.InteractableState.Normal) continue;
                log.Append($"   {behaviour.GetType().Name} on {behaviour.name}: {view.State}");
                foreach (var interactor in view.InteractorViews)
                    log.Append($" <- {(interactor as Component)?.name} ({interactor.GetType().Name})");
                log.Append('\n');
            }
        }
        Debug.Log(log.ToString());
    }

    [MenuItem("VR PC Builder/Debug/Install Next Part", true)]
    [MenuItem("VR PC Builder/Debug/Reset Build", true)]
    [MenuItem("VR PC Builder/Debug/Show Info for Next Part", true)]
    [MenuItem("VR PC Builder/Debug/Log Part Interaction State", true)]
    static bool PlayModeOnly() => EditorApplication.isPlaying;

    // Same regression check vr-pc-builder ran on its RAM snap rule.
    // Lists scene renderers whose bounds intersect a bench panel or a resting part.
    [MenuItem("VR PC Builder/Debug/Check Overlaps")]
    public static void CheckOverlaps()
    {
        var bench = FirstStage();
        if (bench == null) { Debug.LogWarning("PC_OVERLAP: no bench"); return; }
        var targets = new System.Collections.Generic.List<(string, Bounds)>();
        foreach (var canvas in bench.GetComponentsInChildren<Canvas>(true))
        {
            if (canvas.transform.parent != null && canvas.transform.parent.GetComponentInParent<Canvas>(true) != null) continue;
            var rect = (RectTransform)canvas.transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var b = new Bounds(corners[0], Vector3.zero);
            foreach (var c in corners) b.Encapsulate(c);
            b.Expand(0.05f);
            targets.Add((canvas.name + "/" + canvas.transform.parent.name, b));
        }
        foreach (var part in bench.parts)
        {
            var r = part.GetComponentsInChildren<Renderer>();
            if (r.Length == 0) continue;
            var b = r[0].bounds;
            foreach (var x in r) b.Encapsulate(x.bounds);
            targets.Add(("part " + part.partName, b));
        }
        int hits = 0;
        var log = new System.Text.StringBuilder();
        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (renderer.transform.IsChildOf(bench.transform)) continue;   // includes the case area
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;
            if (renderer.GetComponent<DisplayCable>() != null) continue;   // cables lie on things on purpose
            if (renderer.bounds.size.magnitude > 30f) continue; // walls, floor
            foreach (var (name, b) in targets)
                if (b.Intersects(renderer.bounds))
                {
                    hits++;
                    log.AppendLine($"PC_OVERLAP: {name} intersects {GetPath(renderer.transform)} (bounds {renderer.bounds.center} size {renderer.bounds.size})");
                }
        }
        // Resting parts against each other and the board (bench-internal).
        var board = bench.transform.Find("Motherboard");
        for (int i = 0; i < bench.parts.Length; i++)
        {
            var (ni, bi) = targets[targets.Count - bench.parts.Length + i];
            if (bench.parts[i].IsInstalled) continue;
            for (int j = i + 1; j < bench.parts.Length; j++)
            {
                var (nj, bj) = targets[targets.Count - bench.parts.Length + j];
                if (!bench.parts[j].IsInstalled && bi.Intersects(bj)) { hits++; log.AppendLine($"PC_OVERLAP: {ni} intersects {nj}"); }
            }
            if (board != null)
                foreach (var r in board.GetComponentsInChildren<Renderer>())
                    if (bi.Intersects(r.bounds)) { hits++; log.AppendLine($"PC_OVERLAP: {ni} intersects board {r.name}"); break; }
        }
        foreach (var (name, b) in targets)
            log.AppendLine($"PC_OVERLAP target {name}: center {b.center} size {b.size}");
        log.AppendLine($"PC_OVERLAP_DONE {hits} hits");
        System.IO.File.WriteAllText("Logs/pc_overlap.txt", log.ToString());
        Debug.Log(log.ToString());
    }

    static string GetPath(Transform t) => t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;

    [MenuItem("VR PC Builder/Debug/Check Snap Rules")]
    public static void CheckSnapRules()
    {
        var o = Vector3.zero;
        var r = Quaternion.identity;
        bool ok = PCPart.Fits(o, r, o, r, 0.06f, 30f)
            && !PCPart.Fits(Vector3.right, r, o, r, 0.06f, 30f)
            && !PCPart.Fits(o, Quaternion.Euler(0, 90, 0), o, r, 0.06f, 30f)
            && PCPart.Fits(new Vector3(0.04f, 0, 0), Quaternion.Euler(0, 20, 0), o, r, 0.06f, 30f);
        if (ok) Debug.Log("PC_SNAP_CHECKS_OK: correct pose, too far, wrong rotation, forgiving alignment");
        else Debug.LogError("PC snap rule regression check failed.");
    }
}
