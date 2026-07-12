using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Splines;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Generuje retez segmentu spojenych HingeJoint2D podel spline.
	/// Pouziva se pro lana, retezy (SegmentedClimbPath2D) i retezove mosty.
	/// </summary>
	[ExecuteInEditMode]
	[SelectionBase]
	[RequireComponent(typeof(SplineContainer))]
	public class ChainGenerator2D : MonoBehaviour
	{
		[FormerlySerializedAs("bridgeSegmentPrefabs")]
		public GameObject[] segmentPrefabs;
		public SplineContainer splineContainer;
		[FormerlySerializedAs("startBridge")]
		public Rigidbody2D startAnchor;
		[FormerlySerializedAs("endBridge")]
		public Rigidbody2D endAnchor;

		[Header("Align to Spline")]
		public bool autoAlignSegments = true;

		[Header("Chain Breaking")]
		[Tooltip("BreakForce when segment can break, 0 = unbreakable")]
		public bool modifyBreaking = false;
		public float breakForce = float.PositiveInfinity;
		[Tooltip("What happens when a joint breaks")]
		public JointBreakAction2D breakAction = JointBreakAction2D.Disable;

		[Header("Sprite Order")]
		public bool modifySorting = false;
		public int sortingOrderStart = 1;
		[Tooltip("Set sorting layer or leave empty to keep prefabs sorting layer.")]
		public string sortingLayerName = "";

		[Header("Advanced")]
		[Tooltip("Auto regenerate segments when the spline changes in Edit Mode")]
		public bool autoUpdate = false;

		const int maxSegments = 2000;

		float splinePosT;
		int sortingOrder;
		int segmentCount;

		void Reset() => splineContainer = GetComponent<SplineContainer>();
		void OnValidate() { if (splineContainer == null) splineContainer = GetComponent<SplineContainer>(); }

#if UNITY_EDITOR
		void OnEnable() => Spline.Changed += OnSplineChanged;
		void OnDisable() => Spline.Changed -= OnSplineChanged;
		void OnSplineChanged(Spline spline, int knotIndex, SplineModification modification)
		{
			if (splineContainer != null && spline == splineContainer.Spline)
				AutoUpdate();
		}
#endif

		public void AutoUpdate()
		{
			if (autoUpdate)
				Generate();
		}

		public void Generate()
		{
			Clear();
			splinePosT = 0;
			segmentCount = 0;
			sortingOrder = sortingOrderStart;
			Spline spline = splineContainer.Spline;
			startAnchor.transform.position = transform.position + (Vector3)spline.EvaluatePosition(0);
			if (endAnchor != null)
				endAnchor.transform.position = transform.position + (Vector3)spline.EvaluatePosition(1);

			Rigidbody2D rb = startAnchor;
			while (splinePosT < 1f)
			{
				float previousT = splinePosT;
				rb = AttachNewSegment(rb).attachedRigidbody;
				if (splinePosT <= previousT || segmentCount > maxSegments)
				{
					Debug.LogError($"ChainGenerator2D: generation aborted on '{name}' - segment makes no progress along spline (check segment prefab anchor) or segment limit {maxSegments} exceeded.", this);
					break;
				}
			}

			if (endAnchor != null)
				endAnchor.GetComponent<HingeJoint2D>().connectedBody = rb; // ukotveni posledniho clanku ke statickemu HingeJointu v endAnchor
		}

		HingeJoint2D AttachNewSegment(Rigidbody2D parent)
		{
			Spline spline = splineContainer.Spline;
			var segment = CreateSegment();
			segment.name += segmentCount.ToString("00");
			segment.transform.parent = transform;
			float segmentLength = segment.anchor.magnitude;
			spline.GetPointAtLinearDistance(splinePosT, segmentLength, out float nextPointT);
			segment.transform.position = transform.position + (Vector3)spline.EvaluatePosition(nextPointT);
			AlignSegment(segment, parent.transform);
			ApplyBreaking(segment);
			ApplySorting(segment);
			segment.connectedBody = parent;
			splinePosT = nextPointT;
			return segment;
		}

		HingeJoint2D CreateSegment()
		{
			GameObject prefab = segmentPrefabs[segmentCount % segmentPrefabs.Length];
			HingeJoint2D segment;
#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				segment = (PrefabUtility.InstantiatePrefab(prefab) as GameObject).GetComponent<HingeJoint2D>();
				Undo.RegisterCreatedObjectUndo(segment.gameObject, "Generate Chain Segments");
			}
			else
				segment = Instantiate(prefab).GetComponent<HingeJoint2D>();
#else
			segment = Instantiate(prefab).GetComponent<HingeJoint2D>();
#endif
			segmentCount++;
			return segment;
		}

		void AlignSegment(HingeJoint2D segment, Transform parent)
		{
			if (!autoAlignSegments) return;
			segment.transform.LookAt(parent);
			segment.transform.Rotate(0, 90, 0); // kompenzace rotace do 2D
		}

		void ApplySorting(HingeJoint2D segment)
		{
			if (!modifySorting) return;
			SpriteRenderer sr = segment.GetComponentInChildren<SpriteRenderer>();
			if (sr == null) return;
			sr.sortingOrder = sortingOrder++;
			if (!string.IsNullOrEmpty(sortingLayerName))
				sr.sortingLayerName = sortingLayerName;
		}

		void ApplyBreaking(HingeJoint2D segment)
		{
			if (!modifyBreaking) return;
			segment.breakForce = breakForce;
			segment.breakAction = breakAction;
		}

		public void Clear()
		{
			var segments = GetComponentsInChildren<HingeJoint2D>(true);
			foreach (var segment in segments)
			{
				if (startAnchor != null && segment.gameObject == startAnchor.gameObject) continue;
				if (endAnchor != null && segment.gameObject == endAnchor.gameObject) continue;
				DestroySegment(segment.gameObject);
			}
		}

		void DestroySegment(GameObject segment)
		{
#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				Undo.DestroyObjectImmediate(segment);
				return;
			}
#endif
			DestroyImmediate(segment);
		}
	}
}
