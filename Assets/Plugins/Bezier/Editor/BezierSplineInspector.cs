using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BezierSpline))]
public class BezierSplineInspector : Editor
{
    private const int stepsPerCurve = 10;
    private const float directionScale = 0.5f;
    private const float handleSize = 0.04f;
    private const float pickSize = 0.06f;

    private static Color[] modeColors = {
        Color.white,
        Color.green,
        Color.cyan
    };

    private BezierSpline spline;
    private Transform handleTransform;

    public override void OnInspectorGUI()
    {
        spline = target as BezierSpline;

        if (spline.noEditor)
        {
            if (spline.selectedIndex >= 0 && spline.selectedIndex < spline.ControlPointCount)
            {
                EditorGUILayout.LabelField("Selected Point: " + spline.selectedIndex);
                EditorGUI.indentLevel++;
                DrawSelectedPointInspector();
                EditorGUI.indentLevel--;
            }
            else
            {
                EditorGUILayout.HelpBox("Another script is in charge of the Bezier Spline, only selected point details will be shown.", MessageType.None);
            }
        }
        else
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Append point at the end"))
            {
                Undo.RecordObject(spline, "Append point");
                spline.AddCurve();
                EditorUtility.SetDirty(spline);
            }

            if (spline.selectedIndex >= 0 && spline.selectedIndex < spline.ControlPointCount)
            {
                EditorGUILayout.LabelField("Selected Point: " + spline.selectedIndex);
                EditorGUI.indentLevel++;
                DrawSelectedPointInspector();

                GUILayout.BeginHorizontal();
                GUILayout.Space(15);
                if (GUILayout.Button("Add segment after this point"))
                {
                    Undo.RecordObject(spline, "Insert Curve");
                    spline.InsertCurve((spline.selectedIndex + 1) / 3);
                    EditorUtility.SetDirty(spline);
                }
                if (GUILayout.Button("Remove selected point"))
                {
                    Undo.RecordObject(spline, "Remove Point");
                    spline.RemoveCurve((spline.selectedIndex + 1) / 3);
                    EditorUtility.SetDirty(spline);
                }
                GUILayout.EndHorizontal();

                EditorGUI.indentLevel--;
            }
        }
    }

    private void DrawSelectedPointInspector()
    {
        EditorGUI.BeginChangeCheck();
        Vector3 point = EditorGUILayout.Vector3Field("Position", spline.GetControlPoint(spline.selectedIndex));
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Move Point");
            EditorUtility.SetDirty(spline);
            spline.SetControlPoint(spline.selectedIndex, point);
        }
        EditorGUI.BeginChangeCheck();
        BezierSpline.PointMode mode = (BezierSpline.PointMode)EditorGUILayout.EnumPopup("Mode", spline.GetControlPointMode(spline.selectedIndex));
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Change Point Mode");
            spline.SetControlPointMode(spline.selectedIndex, mode);
            EditorUtility.SetDirty(spline);
        }
        EditorGUI.BeginChangeCheck();
        float banking = EditorGUILayout.FloatField("Banking", spline.GetBanking(spline.selectedIndex));
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Change Banking");
            spline.SetBanking(spline.selectedIndex, banking);
            EditorUtility.SetDirty(spline);
        }
    }

    private void OnSceneGUI()
    {
        spline = target as BezierSpline;
        handleTransform = spline.transform;

        Vector3 p0 = ShowPoint(0);
        for (int i = 1; i < spline.ControlPointCount; i += 3)
        {
            Vector3 p1 = ShowPoint(i);
            Vector3 p2 = ShowPoint(i + 1);
            Vector3 p3 = ShowPoint(i + 2);

            Handles.color = Color.gray;

            int node = (spline.selectedIndex + 1) / 3 * 3;
            if (spline.selectedIndex >= 0 && node >= i - 1 && node <= i)
                Handles.color = Color.yellow;

            Handles.DrawLine(p0, p1);

            Handles.color = Color.gray;
            if (spline.selectedIndex >= 0 && node >= i + 1 && node <= i + 2)
                Handles.color = Color.yellow;
            Handles.DrawLine(p2, p3);

            Handles.DrawBezier(p0, p3, p1, p2, Color.white, null, 4f);
            p0 = p3;
        }

        if (spline.debugShowDirection)
        {
            ShowDirections();
        }
    }

    private void ShowDirections()
    {
        int steps = stepsPerCurve * spline.CurveCount;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 point = spline.GetPoint(i / (float)steps);
            Vector3 forward = spline.GetForward(i / (float)steps);
            Vector3 right = spline.GetRight(i / (float)steps, spline.transform.up);
            Vector3 up = spline.GetUp(i / (float)steps, spline.transform.up);
            Handles.color = Color.red;
            Handles.DrawLine(point, point + right * directionScale);
            Handles.color = Color.green;
            Handles.DrawLine(point, point + up * directionScale);
            Handles.color = Color.blue;
            Handles.DrawLine(point, point + forward * directionScale);
        }
    }

    private Vector3 ShowPoint(int index)
    {
        Vector3 point = handleTransform.TransformPoint(spline.GetControlPoint(index));
        float size = HandleUtility.GetHandleSize(point);
        Handles.color = modeColors[(int)spline.GetControlPointMode(index)];
        UnityEditor.Handles.DrawCapFunction capFunction = Handles.RectangleCap;
        if (index % 3 == 0)
        {
            capFunction = Handles.DotCap;
            Handles.color = Color.red;
        }

        if (spline.selectedIndex >= 0)
        {
            int node = (spline.selectedIndex + 1) / 3 * 3;
            if (node >= index - 1 && node <= index + 1)
            {
                capFunction = Handles.DotCap;
            }
        }

        if (Handles.Button(point, Quaternion.LookRotation(Camera.current.transform.forward), size * handleSize, size * pickSize, capFunction))
        {
            spline.selectedIndex = index;
            Repaint();
        }
        if (spline.selectedIndex == index)
        {
            switch (Tools.current)
            {
                case Tool.Move:
                    {
                        EditorGUI.BeginChangeCheck();

                        Quaternion handleRotation = Quaternion.identity;
                        if (Tools.pivotRotation == PivotRotation.Local)
                        {
                            float splinePos = ((index + 1) / 3) / (float)spline.CurveCount;
                            handleRotation = Quaternion.LookRotation(spline.GetForward(splinePos), spline.GetUp(splinePos, spline.transform.up));
                        }

                        point = Handles.DoPositionHandle(point, handleRotation);
                        if (EditorGUI.EndChangeCheck())
                        {
                            Undo.RecordObject(spline, "Move Point");
                            EditorUtility.SetDirty(spline);
                            if (Event.current.shift)
                                spline.SetControlPoints(index, handleTransform.InverseTransformPoint(point));
                            else
                                spline.SetControlPoint(index, handleTransform.InverseTransformPoint(point));
                        }
                    }
                    break;

                case Tool.Rotate:
                    {
                        EditorGUI.BeginChangeCheck();

                        float splinePos = ((index + 1) / 3) / (float)spline.CurveCount;
                        Vector3 forward = spline.GetForward(splinePos);
                        Vector3 up = spline.GetUp(splinePos, spline.transform.up);
                        Quaternion upQuat = Quaternion.AngleAxis(spline.GetBanking(index), forward);

                        Handles.color = Handles.zAxisColor;
                        Handles.DrawLine(point, point + up * size);
                        Quaternion newUp = Handles.Disc(upQuat, point, upQuat * forward, size, false, 0);

                        if (EditorGUI.EndChangeCheck())
                        {
                            Undo.RecordObject(spline, "Move Point");
                            EditorUtility.SetDirty(spline);

                            float newBanking = 0;
                            Vector3 newAxis;
                            newUp.ToAngleAxis(out newBanking, out newAxis);
                            newBanking *= Vector3.Dot(forward, newAxis);

                            spline.SetBanking(index, newBanking);
                        }
                    }
                    break;
            }
        }

        return point;
    }
}