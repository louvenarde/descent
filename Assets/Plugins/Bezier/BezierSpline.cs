using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking.Types;

[ExecuteInEditMode]
public class BezierSpline : MonoBehaviour, ISerializationCallbackReceiver
{
    public enum PointMode
    {
        Free,
        Aligned,
        Mirrored
    }

    [SerializeField]
    private List<Vector3> points;

    [SerializeField]
    private List<float> bankings;

    [SerializeField]
    private List<PointMode> modes;

    public bool debugShowDirection = false;

#if UNITY_EDITOR
    [NonSerialized]
    public HashSet<int> dirty = new HashSet<int>();

    [NonSerialized]
    public bool noEditor = false;

    [NonSerialized]
    public int selectedIndex = -1;
#endif

    public int ControlPointCount
    {
        get
        {
            return points.Count;
        }
    }

    public int CurveCount
    {
        get
        {
            return (points.Count - 1) / 3;
        }
    }

    public int PointIndexToNodeIndex(int pointIndex)
    {
        return (pointIndex + 1) / 3;
    }

    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() {
        // it is required that bankings, modes & points count are in sync with each other
        // since banking was added later we populate the list with a default value if the banking is empty
        if (bankings.Count < modes.Count)
            bankings.AddRange(Enumerable.Repeat<float>(0, modes.Count - bankings.Count));
    }

    public Vector3 GetControlPoint(int pointIndex)
    {
        return points[pointIndex];
    }

    public void SetControlPoint(int pointIndex, Vector3 point)
    {
        if (pointIndex % 3 == 0)
        {
            Vector3 delta = point - points[pointIndex];
            if (pointIndex > 0)
            {
                points[pointIndex - 1] += delta;
            }
            if (pointIndex + 1 < points.Count)
            {
                points[pointIndex + 1] += delta;
            }
        }
        points[pointIndex] = point;
        EnforceMode(pointIndex);
    }

    public void SetControlPoints(int pointIndex, Vector3 point)
    {
        Vector3 delta = point - points[pointIndex];
        for (int i = pointIndex - 1; i < points.Count; i++)
        {
            points[i] += delta;

            int modeIndex = PointIndexToNodeIndex(i);
            dirty.Add(modeIndex);
        }

        EnforceMode(pointIndex);
    }

    public float GetBanking(int pointIndex)
    {
        return bankings[PointIndexToNodeIndex(pointIndex)];
    }

    public void SetBanking(int pointIndex, float banking)
    {
        int bankingIndex = PointIndexToNodeIndex(pointIndex);
        bankings[bankingIndex] = banking;
        dirty.Add(bankingIndex - 1);
        dirty.Add(bankingIndex);
    }

    public PointMode GetControlPointMode(int pointIndex)
    {
        return modes[PointIndexToNodeIndex(pointIndex)];
    }

    public void SetControlPointMode(int pointIndex, PointMode mode)
    {
        modes[PointIndexToNodeIndex(pointIndex)] = mode;
        EnforceMode(pointIndex);
    }

    private void EnforceMode(int pointIndex)
    {
        int modeIndex = PointIndexToNodeIndex(pointIndex);
        PointMode mode = modes[modeIndex];
        if (pointIndex % 3 != 2 || mode != PointMode.Free) dirty.Add(modeIndex);
        if (pointIndex % 3 != 1 || mode != PointMode.Free) dirty.Add(modeIndex - 1);
        if (mode == PointMode.Free || (modeIndex == 0 || modeIndex == modes.Count - 1))
        {
            return;
        }

        int middleIndex = modeIndex * 3;
        int fixedIndex, enforcedIndex;
        if (pointIndex <= middleIndex)
        {
            fixedIndex = middleIndex - 1;
            if (fixedIndex < 0)
            {
                fixedIndex = points.Count - 2;
            }
            enforcedIndex = middleIndex + 1;
            if (enforcedIndex >= points.Count)
            {
                enforcedIndex = 1;
            }
        }
        else
        {
            fixedIndex = middleIndex + 1;
            if (fixedIndex >= points.Count)
            {
                fixedIndex = 1;
            }
            enforcedIndex = middleIndex - 1;
            if (enforcedIndex < 0)
            {
                enforcedIndex = points.Count - 2;
            }
        }

        Vector3 middle = points[middleIndex];
        Vector3 enforcedTangent = middle - points[fixedIndex];
        if (mode == PointMode.Aligned)
        {
            enforcedTangent = enforcedTangent.normalized * Vector3.Distance(middle, points[enforcedIndex]);
        }
        points[enforcedIndex] = middle + enforcedTangent;
    }

    public Vector3 GetPoint(float t)
    {
        int i;
        if (t >= 1f)
        {
            t = 1f;
            i = points.Count - 4;
        }
        else
        {
            t = Mathf.Clamp01(t) * CurveCount;
            i = (int)t;
            t -= i;
            i *= 3;
        }
        return transform.TransformPoint(Bezier.GetPoint(points[i], points[i + 1], points[i + 2], points[i + 3], t));
    }

    public Vector3 GetVelocity(float t)
    {
        int i;
        if (t >= 1f)
        {
            t = 1f;
            i = points.Count - 4;
        }
        else
        {
            t = Mathf.Clamp01(t) * CurveCount;
            i = (int)t;
            t -= i;
            i *= 3;
        }
        return transform.TransformPoint(Bezier.GetFirstDerivative(points[i], points[i + 1], points[i + 2], points[i + 3], t)) - transform.position;
    }

    public Vector3 GetForward(float t)
    {
        return GetVelocity(t).normalized;
    }

    public float GetBankingAt(float t)
    {
        t = Mathf.Clamp01(t) * CurveCount;
        int i = (int)t;
        t -= i;

        if (i < 0) return bankings.First();
        else if (i >= bankings.Count - 1) return bankings.Last();
        else return Mathf.Lerp(bankings[i], bankings[i + 1], t);
    }

    public Vector3 GetRight(float t, Vector3 globalUp)
    {
        Vector3 forward = GetForward(t);
        Vector3 up = Vector3.Cross(forward, Vector3.Cross(globalUp, forward)).normalized;
        up = Quaternion.AngleAxis(GetBankingAt(t), GetForward(t)) * up;

        return Vector3.Cross(up, forward).normalized;
    }

    public Vector3 GetUp(float t, Vector3 globalUp)
    {
        Vector3 forward = GetForward(t);
        Vector3 res = Vector3.Cross(forward, Vector3.Cross(globalUp, forward)).normalized;
        return res = Quaternion.AngleAxis(GetBankingAt(t), GetForward(t)) * res;
    }

    public void AddCurve()
    {
        Vector3 forward = GetForward(1.0f);
        Vector3 point = points[points.Count - 1];
        point += forward * 5;
        points.Add(point);
        point += forward * 5;
        points.Add(point);
        point += forward * 5;
        points.Add(point);

        bankings.Add(bankings[bankings.Count - 1]);
        modes.Add(modes[modes.Count - 1]);
        EnforceMode(points.Count - 4);
        selectedIndex = points.Count - 1;
    }

    public void InsertCurve(int index)
    {
        if(index >= CurveCount)
        {
            AddCurve();
            return;
        }
        Vector3 start = points[(index - 1) * 3 + 1];
        Vector3 end = points[(index - 1) * 3 + 2];

        points.InsertRange(
            (index - 1) * 3 + 2,
            new List<Vector3>{ Vector3.Lerp(start, end, 0.25f), Vector3.Lerp(start, end, 0.5f), Vector3.Lerp(start, end, 0.75f) }
        );

        bankings.Insert(index + 1, bankings[index]);
        modes.Insert(index + 1, modes[index]);
        EnforceMode((index - 1) * 3 + 2);
        selectedIndex = index * 3;
    }

    public void RemoveCurve(int index)
    {
        int pointIndex = index * 3 - 1;
        if (pointIndex < 0) pointIndex = 0;
        if (pointIndex + 3 > points.Count - 1) pointIndex--;
        points.RemoveRange(pointIndex, 3);

        bankings.RemoveAt(index);
        modes.RemoveAt(index);
    }

    public void Reset()
    {
        points = new List<Vector3> {
            new Vector3(1f, 0f, 0f),
            new Vector3(2f, 0f, 0f),
            new Vector3(3f, 0f, 0f),
            new Vector3(4f, 0f, 0f)
        };
        bankings = new List<float>
        {
            0.0f,
            0.0f
        };
        modes = new List<PointMode> {
            PointMode.Free,
            PointMode.Free
        };
    }
}