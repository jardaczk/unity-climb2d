using UnityEngine;

namespace DemonDragon.Climb2D
{
	public enum ClimbPathKind
	{
		Rigid,      // zebrik, kmen, tyc - pevna konstrukce
		Segmented   // lano, retez - fyzikalni segmenty
	}

	/// <summary>
	/// Cesta, po ktere muze postava lezt. Pozice na ceste je parametrizovana t v rozsahu 0..1.
	/// </summary>
	public interface IClimbPath2D
	{
		public ClimbPathKind Kind { get; }
		public float StartLimit { get; }
		public float EndLimit { get; }
		public void Activate();
		public void Deactivate();
		public void GetNearestPoint(Vector3 point, out Vector3 nearest, out float t);
		public float GetLength();
		public void Evaluate(float t, out Vector3 position, out float angle);
		public Vector3 EvaluatePosition(float t);
		public void DebugDraw();
		public Collider2D ActiveCollider { get; }
	}
}
