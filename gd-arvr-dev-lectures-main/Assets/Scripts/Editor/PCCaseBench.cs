using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Stage 2 work area: a second mat on the table behind the player, where the case goes, and a
// wall-mounted tool shelf at the back of that table. Laid out in real metres, then scaled x6
// like the Stage 1 bench.
public static partial class PCBenchSetup
{
    const string CaseRootName = "PC Case Bench";
    const string CaseDeskPath = "ROOM/Furniture/Table2 (1)";
    const string CasePrefabPath = PrefabFolder + "/PCCaseBench.prefab";
    const string StoragePrefabs = "Assets/Imported/TDG Storage Solutions/Prefabs/";

    [MenuItem("VR PC Builder/Add Case Bench to Open Scene")]
    public static void AddCaseBench()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before adding the case bench.");
            return;
        }
        var rig = Object.FindAnyObjectByType<OVRCameraRig>();
        if (rig == null)
        {
            Debug.LogError("No OVRCameraRig in the open scene.");
            return;
        }
        var existing = GameObject.Find(CaseRootName);
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        // The selected table if it is table-sized, otherwise the table behind the Stage 1 bench.
        GameObject desk = null;
        var selected = Selection.activeGameObject;
        if (selected != null && selected.GetComponentInChildren<Renderer>() != null)
        {
            var sb = RendererBounds(selected);
            if (sb.size.x >= 0.5f && sb.size.z >= 0.5f) desk = selected;
        }
        if (desk == null) desk = GameObject.Find(CaseDeskPath);
        if (desk == null)
        {
            Debug.LogError($"No table for the case bench. Select one, or check '{CaseDeskPath}' exists.");
            return;
        }
        var deskBounds = DesktopBounds(desk);

        Vector3 toDesk = deskBounds.center - rig.transform.position;
        toDesk.y = 0;
        Vector3 forward = ClosestAxis(desk.transform, toDesk.sqrMagnitude > 0.0001f ? toDesk.normalized : Vector3.forward);
        float halfDepth = Mathf.Abs(forward.x) * deskBounds.extents.x + Mathf.Abs(forward.z) * deskBounds.extents.z;
        Vector3 top = new Vector3(deskBounds.center.x, deskBounds.max.y, deskBounds.center.z);
        Vector3 position = top - forward * Mathf.Max(0f, halfDepth - 0.25f * WorldScale);
        // Distance from the mat centre to the desk's back edge, in real metres.
        float backEdge = (halfDepth + Vector3.Dot(top - position, forward)) / WorldScale;

        var root = new GameObject(CaseRootName);
        Undo.RegisterCreatedObjectUndo(root, "Add Case Bench");
        root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        BuildCaseBench(root.transform, backEdge);
        root.transform.localScale = Vector3.one * WorldScale;
        ClearMat(root.transform, desk, forward, 0.2f);

        EnsureFolder(PrefabFolder);
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, CasePrefabPath, InteractionMode.UserAction);
        var scene = root.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"PC_CASE_BENCH_OK: built on '{desk.name}', saved {CasePrefabPath} and {scene.path}");
    }

    static void BuildCaseBench(Transform root, float backEdge)
    {
        var mat = Box(root, "Work Mat", new Vector3(0, MatTop / 2, 0), new Vector3(0.7f, MatTop, 0.5f), Mat("Mat", new Color(0.12f, 0.13f, 0.14f)));
        mat.AddComponent<BoxCollider>().sharedMaterial = PartPhysics();

        // The case lies on its right side, open side up and front towards the player, so the
        // motherboard goes in from above like on the Stage 1 bench.
        var pc = InstantiateModel("Case", root);
        pc.transform.localRotation = Quaternion.Euler(0, 0, -90);
        PlaceOn(root, pc, new Vector3(0, MatTop, 0));
        // Static colliders on the panels so loose parts rest in and on the case.
        foreach (var r in pc.GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith("Panel")) r.gameObject.AddComponent<BoxCollider>().sharedMaterial = PartPhysics();

        BuildToolShelf(root, backEdge);
    }

    // Two wall rails standing on the back of the desk, a shelf across them at chest height of a
    // seated player, and two brackets under it. Tools will rest on the shelf.
    static void BuildToolShelf(Transform root, float backEdge)
    {
        var shelfRoot = new GameObject("Tool Shelf").transform;
        shelfRoot.SetParent(root, false);
        const float shelfHeight = 0.32f, shelfDepth = 0.18f, shelfWidth = 0.7f, railX = 0.28f;
        float wallZ = backEdge - 0.01f;

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -railX : railX;
            var rail = Storage("Wall Rack Rail", shelfRoot, $"Rail {i + 1}");
            FitAxis(root, rail, 1, 0.5f);
            PlaceAt(root, rail, new Vector3(x, MatTop, wallZ), new Vector3(0.5f, 0, 1));

            var bracket = Storage("Wall Rack Support", shelfRoot, $"Bracket {i + 1}");
            bracket.transform.localRotation = Quaternion.Euler(0, 90, 0);
            FitAxis(root, bracket, 2, shelfDepth * 0.9f);
            PlaceAt(root, bracket, new Vector3(x, shelfHeight, wallZ), new Vector3(0.5f, 1, 1));
        }

        var shelf = Storage("Wall Rack Shelf", shelfRoot, "Shelf");
        shelf.transform.localRotation = Quaternion.Euler(0, 90, 0);
        var b = LocalBounds(root, shelf);
        shelf.transform.localScale = Vector3.Scale(shelf.transform.localScale,
            new Vector3(shelfDepth / b.size.z, 0.6f, shelfWidth / b.size.x));
        PlaceAt(root, shelf, new Vector3(0, shelfHeight, wallZ), new Vector3(0.5f, 0, 1));
        var collider = shelf.AddComponent<BoxCollider>();
        collider.sharedMaterial = PartPhysics();

        // The storage pack's materials use a built-in shader (magenta in URP), so use our own.
        var frame = Mat("Shelf Frame", new Color(0.18f, 0.19f, 0.21f));
        var board = Mat("Shelf Board", new Color(0.45f, 0.47f, 0.5f));
        foreach (var r in shelfRoot.GetComponentsInChildren<Renderer>())
        {
            var materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = r.transform.IsChildOf(shelf.transform) ? board : frame;
            r.sharedMaterials = materials;
        }
    }

    static GameObject Storage(string prefab, Transform parent, string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(StoragePrefabs + prefab + ".prefab");
        if (asset == null) throw new System.Exception($"Prefab not found: {StoragePrefabs}{prefab}.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go;
    }

    // Scales a model evenly so its size along `axis` (0 x, 1 y, 2 z, in `space`) is `size` metres.
    static void FitAxis(Transform space, GameObject go, int axis, float size)
    {
        var b = LocalBounds(space, go);
        if (b.size[axis] > 0.0001f) go.transform.localScale *= size / b.size[axis];
    }

    // Moves a model so its bottom centre is at `point`.
    static void PlaceOn(Transform space, GameObject go, Vector3 point) => PlaceAt(space, go, point, new Vector3(0.5f, 0, 0.5f));

    // Moves a model so the point of its bounds at `pivot` (0..1 per axis) lands on `point`.
    static void PlaceAt(Transform space, GameObject go, Vector3 point, Vector3 pivot)
    {
        var b = LocalBounds(space, go);
        var at = b.min + Vector3.Scale(b.size, pivot);
        go.transform.localPosition += point - at;
    }
}
