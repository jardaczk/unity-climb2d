using UnityEngine;

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Jeden fyzikalni clanek SegmentedClimbPath2D (lana/retezu). Udrzuje si sve t-rozsahy na celkove ceste.
	/// </summary>
	[SelectionBase]
	[RequireComponent(typeof(HingeJoint2D))]
	public class ClimbSegment2D : MonoBehaviour
	{
		[SerializeField] Collider2D coll;
		[SerializeField] Rigidbody2D rb;
		[SerializeField] HingeJoint2D joint;

		public Collider2D Collider => coll;
		public Vector2 Center => coll.bounds.center;
		public Vector2 Start => joint.connectedBody.position;
		public Vector2 End => rb.position;
		public float Length { get; private set; }
		public float LengthT { get; set; }
		public float StartT { get; set; }
		public float EndT { get; set; }
		public float Angle => Vector2.SignedAngle(Start - End, Vector2.up);

		public void Init() => Length = Vector2.Distance(Start, End);
	}
}
