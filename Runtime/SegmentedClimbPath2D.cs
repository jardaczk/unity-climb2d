using UnityEngine;

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Lezeci cesta slozena z fyzikalnich segmentu (lano, retez). Segmenty jsou ClimbSegment2D v potomcich.
	/// </summary>
	[SelectionBase]
	public class SegmentedClimbPath2D : MonoBehaviour, IClimbPath2D
	{
		[Range(0f, 3f)]
		public float startLimitM = 0.05f;
		[Range(0f, 3f)]
		public float endLimitM = 0.05f;

		public ClimbPathKind Kind => ClimbPathKind.Segmented;
		public float StartLimit { get; private set; }
		public float EndLimit { get; private set; }

		ClimbSegment2D[] segments;
		float length;

		ClimbSegment2D ActiveSegment { get; set; }
		public Collider2D ActiveCollider => ActiveSegment != null ? ActiveSegment.Collider : null;

		public void Activate()
		{
			if (segments != null) return;
			InitSegments();
			UpdateLimits();
		}

		public void Deactivate()
		{
			ActiveSegment = null;
			segments = null;
		}

		public void Evaluate(float t, out Vector3 position, out float angle)
		{
			position = EvaluatePosition(t);
			angle = ActiveSegment.Angle;
		}

		public Vector3 EvaluatePosition(float t)
		{
			t = Mathf.Clamp01(t);
			ActiveSegment = FindSegment(t);
			return Vector2.Lerp(ActiveSegment.Start, ActiveSegment.End, Mathf.InverseLerp(ActiveSegment.StartT, ActiveSegment.EndT, t));
		}

		public float GetLength() => length;

		public void GetNearestPoint(Vector3 point, out Vector3 nearest, out float t) // chytneme se nejblizsiho segmentu
		{
			float distance = float.PositiveInfinity;
			foreach (var segment in segments)
			{
				float d = Vector2.SqrMagnitude(segment.Center - (Vector2)point);
				if (d < distance)
				{
					distance = d;
					ActiveSegment = segment;
				}
			}
			nearest = NearestPointOnFiniteLine(ActiveSegment.Start, ActiveSegment.End, point);
			t = Mathf.Lerp(ActiveSegment.StartT, ActiveSegment.EndT, InverseLerpVector2(ActiveSegment.Start, ActiveSegment.End, nearest));
		}

		ClimbSegment2D FindSegment(float t)
		{
			if (ActiveSegment != null && ActiveSegment.StartT <= t && t <= ActiveSegment.EndT) // velka sance, ze testovana pozice je blizko aktivniho segmentu
				return ActiveSegment;

			foreach (var segment in segments)
			{
				if (segment.StartT <= t && t <= segment.EndT)
					return segment;
			}
			return null;
		}

		void InitSegments()
		{
			segments = GetComponentsInChildren<ClimbSegment2D>(true);
			if (segments.Length == 0)
			{
				segments = null;
				return;
			}

			length = 0;
			foreach (var segment in segments)
			{
				segment.Init();
				length += segment.Length;
			}

			float t = 0;
			foreach (var segment in segments)
			{
				segment.LengthT = segment.Length / length;
				segment.StartT = t;
				t += segment.LengthT;
				segment.EndT = t;
			}
		}

		public void UpdateLimits()
		{
			if (segments == null) return;
			StartLimit = startLimitM / GetLength();
			EndLimit = 1f - (endLimitM / GetLength());
		}

		static Vector2 NearestPointOnFiniteLine(Vector2 start, Vector2 end, Vector2 point)
		{
			Vector2 line = end - start;
			float len = line.magnitude;
			line.Normalize();
			float d = Mathf.Clamp(Vector2.Dot(point - start, line), 0f, len);
			return start + line * d;
		}

		static float InverseLerpVector2(Vector2 start, Vector2 end, Vector2 point)
		{
			if (Mathf.Abs(start.x - end.x) > Mathf.Abs(start.y - end.y))
				return Mathf.InverseLerp(start.x, end.x, point.x);
			return Mathf.InverseLerp(start.y, end.y, point.y);
		}

		public void DebugDraw()
		{
			if (segments == null) return;
			foreach (var segment in segments)
				Debug.DrawLine(segment.Start, segment.End, Color.red);
		}

#if UNITY_EDITOR
		void OnDrawGizmosSelected()
		{
			RebuildForEditor();
			if (segments == null) return;
			ClimbDebugDraw.DrawPoint(EvaluatePosition(StartLimit), Color.red);
			ClimbDebugDraw.DrawPoint(EvaluatePosition(EndLimit), Color.red);
		}

		public void RebuildForEditor()
		{
			InitSegments();
			UpdateLimits();
		}
#endif
	}
}
