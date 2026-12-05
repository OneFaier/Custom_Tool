using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

[EditorTool("LD Placement Tool")]
public class LDPlacementTool : EditorTool
{
    private GameObject prefabToPlace;
    private float gridSize = 1f;
    private float heightOffset = 0f;
    private float yawStep = 90f;
    private float currentYaw = 0f;
    private bool alignToNormal = false;
    private LayerMask raycastMask = ~0;

    private GUIContent iconContent;

    public override GUIContent toolbarIcon
    {
        get
        {
            if (iconContent == null)
            {
                Texture tex = EditorGUIUtility.IconContent("d_CreateAddNew")?.image
                           ?? EditorGUIUtility.IconContent("CreateAddNew")?.image
                           ?? EditorGUIUtility.IconContent("d_MoveTool")?.image;
                iconContent = new GUIContent(tex, "LD Placement Tool");
            }
            return iconContent;
        }
    }

    public override void OnToolGUI(EditorWindow window)
    {
        if (window is not SceneView)
            return;

        DrawSettingsPanel();
        HandleSceneInput();
    }

    private void DrawSettingsPanel()
    {
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(10, 10, 260, 210), "LD Placement & Snap", "Window");
        prefabToPlace = (GameObject)EditorGUILayout.ObjectField("Prefab", prefabToPlace, typeof(GameObject), false);
        gridSize = Mathf.Max(0f, EditorGUILayout.FloatField("Pas de grille (0 = off)", gridSize));
        heightOffset = EditorGUILayout.FloatField("Décalage hauteur", heightOffset);
        alignToNormal = GUILayout.Toggle(alignToNormal, "Aligner sur la normale");

        GUILayout.BeginHorizontal();
        yawStep = Mathf.Max(1f, EditorGUILayout.FloatField("Pas rotation", yawStep));
        if (GUILayout.Button($"+{yawStep}°", GUILayout.Width(55)))
        {
            currentYaw = (currentYaw + yawStep) % 360f;
        }
        GUILayout.EndHorizontal();

        GUILayout.Label(prefabToPlace != null
            ? "Shift + Clic : Placer Prefab | R : Tourner"
            : "Shift + Clic : Snap Sélection | R : Tourner", EditorStyles.miniLabel);

        GUILayout.EndArea();
        Handles.EndGUI();
    }

    private void HandleSceneInput()
    {
        Event e = Event.current;

        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.R && !e.alt)
        {
            currentYaw = (currentYaw + yawStep) % 360f;
            e.Use();
            SceneView.RepaintAll();
            return;
        }

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, raycastMask))
            return;

        Vector3 targetPos = GetSnappedPosition(hit.point, hit.normal);
        Quaternion targetRot = GetTargetRotation(hit.normal);

        DrawPreview(targetPos, hit.normal);

        if (e.type == EventType.MouseDown && e.button == 0 && e.shift && !e.alt)
        {
            PlaceOrSnap(targetPos, targetRot);
            e.Use();
        }
    }

    private Vector3 GetSnappedPosition(Vector3 hitPoint, Vector3 normal)
    {
        Vector3 pos = hitPoint + normal * heightOffset;

        if (gridSize > 0.001f)
        {
            pos.x = Mathf.Round(pos.x / gridSize) * gridSize;
            pos.y = Mathf.Round(pos.y / gridSize) * gridSize;
            pos.z = Mathf.Round(pos.z / gridSize) * gridSize;
        }

        return pos;
    }

    private Quaternion GetTargetRotation(Vector3 normal)
    {
        Quaternion yawRot = Quaternion.Euler(0f, currentYaw, 0f);
        if (!alignToNormal)
            return yawRot;

        return Quaternion.FromToRotation(Vector3.up, normal) * yawRot;
    }

    private void DrawPreview(Vector3 pos, Vector3 normal)
    {
        float handleSize = gridSize > 0.001f ? gridSize * 0.5f : 0.35f;
        Handles.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Handles.DrawWireCube(pos, Vector3.one * handleSize);

        Handles.color = Color.yellow;
        Handles.DrawLine(pos, pos + normal * 0.75f);
    }

    private void PlaceOrSnap(Vector3 pos, Quaternion rot)
    {
        if (prefabToPlace != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabToPlace);
            if (instance == null)
                instance = Instantiate(prefabToPlace);

            instance.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(instance, "LD Place Prefab");
            Selection.activeGameObject = instance;
            return;
        }

        foreach (GameObject go in Selection.gameObjects)
        {
            Undo.RecordObject(go.transform, "LD Snap Object");
            go.transform.SetPositionAndRotation(pos, rot);
        }
    }
}