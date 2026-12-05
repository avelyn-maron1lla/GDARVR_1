using UnityEditor;
using UnityEngine;

// Stage 3 start, built by Add PC Bench: our monitor at the back of the case table with its HDMI
// cable lying loose; once the case is built the player plugs the cable into the graphics card.
// Also swaps the office's own monitors for our model.
public static partial class PCBenchSetup
{
    const string RoomObjectsPath = "ROOM/Objects";
    const string RoomMonitorPrefix = "PC Monitor";

    // In the case bench's real-metre space (before the x6 scale), +z away from the player.
    static void BuildMonitorStage(Transform root, float backEdge, PCBuildController stage1, PCBuildController stage2)
    {
        // Monitor on the back of the desk, behind the case, screen to the player.
        var monitor = InstantiateModel("Monitor", root);
        monitor.name = "Monitor";
        monitor.transform.localPosition = new Vector3(0, 0, backEdge - 0.14f);
        var monitorBounds = LocalBounds(root, monitor);
        monitor.transform.localPosition += Vector3.up * (-monitorBounds.min.y);
        MonitorColliders(monitor);

        // The cable's monitor end: a plug in the monitor's HDMI port (Blender x 0.05, y 0.038, z 0.17).
        var fixedPlug = InstantiateModel("HDMI Plug", monitor.transform);
        fixedPlug.name = "HDMI Plug (monitor)";
        fixedPlug.transform.localPosition = PlugOrigin(new Vector3(0.05f, 0.17f, 0.038f), Vector3.forward);
        var monitorEnd = new GameObject("Cable End").transform;
        monitorEnd.SetParent(fixedPlug.transform, false);
        monitorEnd.localPosition = new Vector3(0, 0, PlugBack);

        // The loose end. Its socket is on the graphics card's HDMI port (Blender x -0.1075, z 0.058;
        // the port opens towards -x, out of the case's top expansion slot), so it rides along with the board.
        PCPart gpu = null, board = null;
        foreach (var p in stage1.parts) if (p.partName == "GPU") gpu = p;
        foreach (var p in stage2.parts) if (p.partName == "Motherboard") board = p;
        var socket = new GameObject("HDMI Socket").transform;
        socket.SetParent(gpu.transform, false);
        socket.localPosition = PlugOrigin(new Vector3(-0.109f, 0.058f, 0f), Vector3.left);
        socket.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.up);

        var cable = NewPart(root, "HDMI Cable");
        InstantiateModel("HDMI Plug", cable.transform);
        var plugEnd = new GameObject("Cable End").transform;
        plugEnd.SetParent(cable.transform, false);
        plugEnd.localPosition = new Vector3(0, 0, PlugBack);
        var cablePart = Finish(cable, new[] { socket }, new Renderer[0], 0.03f, 35f,
            "HDMI Cable", "HDMI 2.0 cable (1.5 m)", "Cable",
            "HDMI 2.0, up to 4K at 60 Hz\n19-pin Type A plugs\n1.5 m",
            "Carries the picture (and sound) from the graphics card to the monitor.",
            "One end is in the monitor's HDMI port; the other plugs into an HDMI port on the graphics card.",
            "Plug the monitor's cable into the graphics card's HDMI port, on the back of the case.",
            new Vector3(0.34f, -MatTop, -0.2f), Quaternion.Euler(0, -90, 0));
        cablePart.needs = new[] { board };
        cablePart.requires = stage2.parts;
        cablePart.restAreas = new[] { root };
        cablePart.preview = RenderPreview(cable);

        var line = new GameObject("Cable Line");
        line.transform.SetParent(root, false);
        var lineRenderer = line.AddComponent<LineRenderer>();
        lineRenderer.sharedMaterial = Mat("HDMI Cable", new Color(0.03f, 0.03f, 0.035f));
        lineRenderer.widthMultiplier = 0.0055f * WorldScale;
        lineRenderer.numCapVertices = 2;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var drawn = line.AddComponent<DisplayCable>();
        drawn.monitorEnd = monitorEnd;
        drawn.plugEnd = plugEnd;
        // Down behind the monitor, under the screen beside its base, along the case's right side to
        // the front corner: the plug reaches the back panel from there without crossing the case.
        var route = new[] { new Vector3(0.07f, 0, backEdge - 0.01f), new Vector3(0.17f, 0, backEdge - 0.13f),
                            new Vector3(0.27f, 0, 0.2f), new Vector3(0.27f, 0, -0.21f) };
        drawn.route = new Transform[route.Length];
        for (int i = 0; i < route.Length; i++)
        {
            drawn.route[i] = new GameObject($"Route {i + 1}").transform;
            drawn.route[i].SetParent(line.transform, false);
            drawn.route[i].localPosition = route[i] + Vector3.up * 0.004f;
        }

        var stage = new GameObject("Monitor Stage");
        stage.transform.SetParent(root, false);
        var controller = stage.AddComponent<PCBuildController>();
        controller.parts = new[] { cablePart };
        controller.previousStage = stage2;
        stage2.nextStage = controller;
        controller.infoPanel = stage2.infoPanel;
        controller.hintPanel = stage2.hintPanel;
        controller.phone = stage1.phone;
        controller.stageName = "Stage 3, the monitor.";
        controller.completeMessage = "The monitor is connected.";
    }

    // The plug's own numbers (Tools/Blender/pc_part_models.py build_hdmi_plug): tip front 28 mm in
    // front of its origin, cable out of the back 35 mm behind it. The tip goes 8 mm into the port.
    const float PlugTip = 0.028f, PlugBack = 0.035f, PlugDepth = 0.008f;

    // Where the plug's origin goes for a port opening at `port`, facing `outward`.
    static Vector3 PlugOrigin(Vector3 port, Vector3 outward) => port + outward * (PlugTip - PlugDepth);

    // Two boxes, the panel and the base, so parts and the player bump into the monitor but can
    // still lie under the screen.
    static void MonitorColliders(GameObject monitor)
    {
        foreach (var (center, size) in new[] { (new Vector3(0, 0.26f, 0.012f), new Vector3(0.54f, 0.32f, 0.05f)),
                                               (new Vector3(0, 0.006f, 0.03f), new Vector3(0.24f, 0.012f, 0.18f)) })
        {
            var box = monitor.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
    }

    // Hides the office's monitors (ROOM/Objects/Display...) and puts one of ours in each spot,
    // facing the Stage 1 bench, screen on.
    static void ReplaceRoomMonitors(Transform bench)
    {
        var objects = GameObject.Find(RoomObjectsPath);
        if (objects == null) return;
        var screenOn = Mat("Monitor Screen On", new Color(0f, 0.45f, 1f));
        screenOn.EnableKeyword("_EMISSION");
        screenOn.SetColor("_EmissionColor", new Color(0f, 0.3f, 0.75f));
        screenOn.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        foreach (Transform t in objects.transform)
            if (t.name.StartsWith(RoomMonitorPrefix)) Undo.DestroyObjectImmediate(t.gameObject);
        foreach (Transform t in objects.transform)
        {
            if (!t.name.StartsWith("Display")) continue;
            Undo.RecordObject(t.gameObject, "Hide office monitor");
            t.gameObject.SetActive(true);
            var renderers = t.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) continue;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            t.gameObject.SetActive(false);

            Vector3 toBench = bench.position - b.center;
            toBench.y = 0;
            Vector3 facing = ClosestAxis(t, toBench.normalized);
            var monitor = InstantiateModel("Monitor", objects.transform);
            Undo.RegisterCreatedObjectUndo(monitor, "Add office monitor");
            monitor.name = $"{RoomMonitorPrefix} ({t.name})";
            monitor.transform.localScale = Vector3.one * WorldScale / objects.transform.lossyScale.x;
            monitor.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.LookRotation(-facing, Vector3.up));
            MonitorColliders(monitor);
            foreach (var r in monitor.GetComponentsInChildren<Renderer>())
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && materials[i].name == "Monitor Screen") materials[i] = screenOn;
                r.sharedMaterials = materials;
            }
        }
    }
}
