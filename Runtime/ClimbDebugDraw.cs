using UnityEngine;
using UnityEngine.Splines;

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Minimalni debug kresleni pro Climb2D - bez zavislosti na projektovych utilitach.
	/// </summary>
	internal static class ClimbDebugDraw
	{
		public static void DrawPoint(Vector2 point, Color color, float size = 0.1f)
		{
			Debug.DrawLine(new Vector2(point.x, point.y + size), new Vector2(point.x, point.y - size), color);
			Debug.DrawLine(new Vector2(point.x - size, point.y), new Vector2(point.x + size, point.y), color);
		}

		public static void DrawSpline(Spline spline, Color color, float step = 0.01f)
		{
			float t = 0;
			Vector3 pos1 = spline.EvaluatePosition(0);
			while (t < 1f)
			{
				t += step;
				Vector3 pos2 = spline.EvaluatePosition(t);
				Debug.DrawLine(pos1, pos2, color);
				pos1 = pos2;
			}
		}
	}
}
