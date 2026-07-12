using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;
using U2D = UnityEngine.U2D;

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Lezeci cesta pro pevne konstrukce (zebrik, kmen, tyc) vykreslovane pres SpriteShape.
	/// Spline ze SpriteShape se konvertuje do Splines.Spline vyhodnocovane ve world space.
	/// </summary>
	[SelectionBase]
	[RequireComponent(typeof(U2D.SpriteShapeController))]
	public class RigidClimbPath2D : MonoBehaviour, IClimbPath2D
	{
		[Range(0f, 3f)]
		public float startLimitM = 0.1f;
		[Range(0f, 3f)]
		public float endLimitM = 0.1f;

		public ClimbPathKind Kind => ClimbPathKind.Rigid;
		public float StartLimit { get; private set; }
		public float EndLimit { get; private set; }

		Spline Spline { get; set; }
		U2D.SpriteShapeController ssc;
		Collider2D coll;

		void Awake()
		{
			ssc = GetComponent<U2D.SpriteShapeController>();
			coll = GetComponent<Collider2D>();
		}

		public void Activate()
		{
			if (Spline != null) return;
			Spline = GetSplineFromSpriteShape(ssc);
			UpdateLimits();
		}

		public void Deactivate() => Spline = null;

		public Collider2D ActiveCollider => coll;

		public float GetLength() => Spline.GetLength();

		public void Evaluate(float t, out Vector3 position, out float angle)
		{
			Spline.Evaluate(t, out float3 pos, out var tangent, out _);
			position = pos;
			angle = Vector2.SignedAngle((Vector3)tangent, Vector2.up);
		}

		public Vector3 EvaluatePosition(float t) => (Vector3)Spline.EvaluatePosition(t);

		public void GetNearestPoint(Vector3 point, out Vector3 nearest, out float t)
		{
			SplineUtility.GetNearestPoint(Spline, point, out float3 nearestInternal, out t);
			nearest = nearestInternal;
		}

		Spline GetSplineFromSpriteShape(U2D.SpriteShapeController controller) // ze SpriteShape konvertujeme spline do Splines.Spline, se kterou se dobre pracuje ve world space
		{
			if (controller == null) return null;
			U2D.Spline u2dSpline = controller.spline;
			Transform tr = controller.transform;
			Spline spline = new();
			for (int i = 0; i < u2dSpline.GetPointCount(); i++)
				spline.Add(new BezierKnot(tr.TransformPoint(u2dSpline.GetPosition(i)), tr.TransformVector(u2dSpline.GetLeftTangent(i)), tr.TransformVector(u2dSpline.GetRightTangent(i))));
			return spline;
		}

		public void UpdateLimits()
		{
			if (Spline == null) return;
			StartLimit = startLimitM / GetLength();
			EndLimit = 1f - (endLimitM / GetLength());
		}

		public void DebugDraw()
		{
			if (Spline == null) return;
			ClimbDebugDraw.DrawSpline(Spline, Color.blue);
		}

#if UNITY_EDITOR
		void OnDrawGizmosSelected()
		{
			RebuildForEditor();
			if (Spline == null) return;
			ClimbDebugDraw.DrawPoint((Vector3)Spline.EvaluatePosition(StartLimit), Color.red);
			ClimbDebugDraw.DrawPoint((Vector3)Spline.EvaluatePosition(EndLimit), Color.red);
		}

		public void RebuildForEditor()
		{
			Spline = GetSplineFromSpriteShape(GetComponent<U2D.SpriteShapeController>());
			UpdateLimits();
		}
#endif
	}
}
