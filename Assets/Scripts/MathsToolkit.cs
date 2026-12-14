using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Assertions;
using System.Collections.Generic;

public static class MathsToolkit
{

	public static int GetClosestPointFrom(this IList<Vector3> points, Vector3 point)
	{
		float closestDist = float.PositiveInfinity;
		int index = 0;
		for (int i = 0; i < points.Count; i++) {
			float mag = (points [i] - point).sqrMagnitude;

			if (mag < closestDist) {
				closestDist = mag;
				index = i;
			}
		}

		return index;
	}

    public static float GetTriangleArea(this Vector3[] triangle)
    {
        float sideA = (triangle[0] - triangle[1]).magnitude;
        float sideB = (triangle[1] - triangle[2]).magnitude;
        float sideC = (triangle[2] - triangle[0]).magnitude;
        float semiPerimeter = (sideA + sideB + sideC) / 2;
        float area = Mathf.Sqrt(semiPerimeter * (semiPerimeter - sideA) * (semiPerimeter - sideB) * (semiPerimeter - sideC));

        return area;
    }

    public static Vector3 GetRandomPointInTriangle(Vector3[] triangle, float randomA01, float randomB01)
    {
        Assert.AreEqual(triangle.Length, 3);

        Vector3 pointOnLineAB = Vector3.Lerp(triangle[0], triangle[1], randomA01);
        
        Vector3 randomPoint = Vector3.Lerp(pointOnLineAB, triangle[2], randomB01);

        return randomPoint;
    }

    public static bool GetCirclesIntersection(Vector3 c1, float r1, Vector3 c2, float r2,
        out Vector3 a1, out Vector3 a2)
    {
        a1 = new Vector3();
        a2 = new Vector3();

        // Find the distance between the centers.
        float dx = c1.x - c2.x;
        float dy = c1.z - c2.z;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        // See how many solutions there are.
        if (dist > r1 + r2)
        {
            return false;
        }
        else if (dist < Math.Abs(r1 - r2))
        {
            return false;
        }
        else if ((dist == 0) && (r1 == r2))
        {
            return false;
        }
        else
        {
            // Find a and h.
            double a = (r1 * r1 -
                r2 * r2 + dist * dist) / (2 * dist);
            double h = Math.Sqrt(r1 * r1 - a * a);

            // Find P2.
            double cx2 = c1.x + a * (c2.x - c1.x) / dist;
            double cy2 = c1.z + a * (c2.z - c1.z) / dist;

            // Get the points P3.
            a1 = new Vector3(
                (float)(cx2 + h * (c2.z - c1.z) / dist),
                0f,
                (float)(cy2 - h * (c2.x - c1.x) / dist));
            a2 = new Vector3(
                (float)(cx2 - h * (c2.z - c1.z) / dist),
                0f,
                (float)(cy2 + h * (c2.x - c1.x) / dist));

            // See if we have 1 or 2 solutions.
            return true;
        }
    }

	public static Vector2 ReverseX(this Vector2 vec2)
	{
		return new Vector2 (-vec2.x, vec2.y);
	}

    public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis)
    {
        float unsignedAngle = Vector3.Angle(from, to);

        float cross_x = from.y * to.z - from.z * to.y;
        float cross_y = from.z * to.x - from.x * to.z;
        float cross_z = from.x * to.y - from.y * to.x;
        float sign = Mathf.Sign(axis.x * cross_x + axis.y * cross_y + axis.z * cross_z);
        return unsignedAngle * sign;
    }
}
