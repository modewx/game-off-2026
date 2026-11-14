using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(OcclussionCaster))]
public class PointTargetEditor : Editor
{
    // Dot size as a fraction of HandleUtility.GetHandleSize (1.0 is roughly a whole move gizmo).
    private const float DotSizeFactor = 0.08f;
    private const float LabelOffsetFactor = 0.2f;

    private int selectedIndex = -1;

    private void OnDisable()
    {
        // Give the object's own move handle back when the object is deselected.
        Tools.hidden = false;
    }

    private void OnSceneGUI()
    {
        OcclussionCaster pointTarget = (OcclussionCaster)target;

        if (pointTarget == null || pointTarget.raycastPoints == null || pointTarget.raycastPoints.Count == 0)
        {
            selectedIndex = -1;
            Tools.hidden = false;
            return;
        }

        if (selectedIndex >= pointTarget.raycastPoints.Count)
            selectedIndex = -1;

        Transform transform = pointTarget.transform;

        // While a point is being moved, hide the object's own move handle so the object isn't dragged by mistake.
        Tools.hidden = selectedIndex >= 0 && Tools.current == Tool.Move;

        // Follow the Scene view's Global/Local toggle, like the built-in Move tool does.
        Quaternion handleRotation = Tools.pivotRotation == PivotRotation.Local ? transform.rotation : Quaternion.identity;

        // Remember who owns the mouse before the point handles run, to tell afterwards whether one of them took a click.
        int hotControlBefore = GUIUtility.hotControl;

        for (int i = 0; i < pointTarget.raycastPoints.Count; i++)
        {
            Vector3 worldPos = transform.TransformPoint(pointTarget.raycastPoints[i]);
            float handleSize = HandleUtility.GetHandleSize(worldPos);
            float dotSize = handleSize * DotSizeFactor;

            Handles.color = (i == selectedIndex) ? Color.yellow : Color.white;
            if (Handles.Button(worldPos, Quaternion.identity, dotSize, dotSize, Handles.DotHandleCap))
            {
                // Clicking the selected point again deselects it.
                selectedIndex = (i == selectedIndex) ? -1 : i;
                Repaint();
            }

            Handles.Label(worldPos + Vector3.up * (handleSize * LabelOffsetFactor), $"Point {i}");

            if (i == selectedIndex && Tools.current == Tool.Move)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 newWorldPos = Handles.PositionHandle(worldPos, handleRotation);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(pointTarget, $"Move Point {i}");
                    pointTarget.raycastPoints[i] = transform.InverseTransformPoint(newWorldPos);
                }
            }
        }

        DeselectPointOnOutsideClick(hotControlBefore);
    }

    // A left click that none of the point handles took (for example on the object itself) goes back to editing
    // the whole object: the point is deselected and the object's own move gizmo shows again. The click isn't
    // consumed, so Unity's normal scene picking still runs.
    private void DeselectPointOnOutsideClick(int hotControlBefore)
    {
        Event e = Event.current;

        // rawType still reports MouseDown if Unity's scene selection already used the event before this editor ran.
        bool leftClick = e.rawType == EventType.MouseDown && e.button == 0 && !e.alt;
        bool pointHandleTookClick = GUIUtility.hotControl != hotControlBefore;

        if (selectedIndex < 0 || !leftClick || pointHandleTookClick)
            return;

        selectedIndex = -1;
        Tools.hidden = false;
        SceneView.RepaintAll();
    }
}
