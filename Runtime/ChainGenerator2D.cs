using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Splines;
using Unity.Mathematics;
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
		[Tooltip("Optional anchors along the chain: each is pinned to the spline's inner knot nearest to it, and the chain runs on as one climb path. Each needs a HingeJoint2D, like endAnchor. Knots without an anchor only bend the spline (a sag between two eyes).")]
		public Rigidbody2D[] midAnchors = new Rigidbody2D[0];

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
			var pins = PinnedKnots(spline);
			int pinned = pins.Count;
			for (int span = 0; span <= pinned; span++)
			{
				// A span runs to the next pinned knot, the last one to the end of the spline.
				float spanEndT = span < pinned ? spline.ConvertIndexUnit(pins[span].knot, PathIndexUnit.Knot, PathIndexUnit.Normalized) : 1f;
				Vector3 spanEnd = transform.position + (Vector3)spline.EvaluatePosition(spanEndT);
				while (splinePosT < spanEndT)
				{
					// The rest of a span shorter than half a link is left to the anchor's hinge.
					if (span < pinned && Vector2.Distance(rb.transform.position, spanEnd) < SegmentLength() * 0.5f) break;
					float previousT = splinePosT;
					rb = AttachNewSegment(rb, spanEndT).attachedRigidbody;
					if (splinePosT <= previousT || segmentCount > maxSegments)
					{
						Debug.LogError($"ChainGenerator2D: generation aborted on '{name}' - segment makes no progress along spline (check segment prefab anchor) or segment limit {maxSegments} exceeded.", this);
						return;
					}
				}
				if (span < pinned)
				{
					var anchor = pins[span].anchor;
					anchor.transform.position = spanEnd;
					anchor.GetComponent<HingeJoint2D>().connectedBody = rb;
					rb = anchor;
					splinePosT = spanEndT;
				}
			}

			if (endAnchor != null)
				endAnchor.GetComponent<HingeJoint2D>().connectedBody = rb; // ukotveni posledniho clanku ke statickemu HingeJointu v endAnchor
		}

		// Each mid anchor goes to the inner knot nearest to it; ordered along the spline.
		System.Collections.Generic.List<(int knot, Rigidbody2D anchor)> PinnedKnots(Spline spline)
		{
			var pins = new System.Collections.Generic.List<(int knot, Rigidbody2D anchor)>();
			if (midAnchors == null || spline.Count < 3) return pins;
			foreach (var anchor in midAnchors)
			{
				if (anchor == null) continue;
				int best = -1; float bestD = float.PositiveInfinity;
				for (int k = 1; k < spline.Count - 1; k++)
				{
					if (pins.Exists(p => p.knot == k)) continue;
					float d = Vector2.Distance(anchor.transform.position, transform.position + (Vector3)(float3)spline[k].Position);
					if (d < bestD) { bestD = d; best = k; }
				}
				if (best >= 0) pins.Add((best, anchor));
			}
			pins.Sort((a, b) => a.knot.CompareTo(b.knot));
			return pins;
		}

		float SegmentLength() => segmentPrefabs[segmentCount % segmentPrefabs.Length].GetComponent<HingeJoint2D>().anchor.magnitude;

		HingeJoint2D AttachNewSegment(Rigidbody2D parent, float limitT = 1f)
		{
			Spline spline = splineContainer.Spline;
			var segment = CreateSegment();
			segment.name += segmentCount.ToString("00");
			segment.transform.parent = transform;
			float segmentLength = segment.anchor.magnitude;
			spline.GetPointAtLinearDistance(splinePosT, segmentLength, out float nextPointT);
			nextPointT = Mathf.Min(nextPointT, limitT);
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
			// Jen rotace kolem Z: 3D LookAt otoci clanek retezu vedouciho doleva o 180 kolem Y,
			// takze kresba a 2D kloub ukazuji opacne a retez se rozpadne.
			Vector2 d = segment.transform.position - parent.position;
			segment.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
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
				if (IsMidAnchor(segment.gameObject)) continue;
				DestroySegment(segment.gameObject);
			}
		}

		bool IsMidAnchor(GameObject go)
		{
			if (midAnchors == null) return false;
			foreach (var a in midAnchors) if (a != null && a.gameObject == go) return true;
			return false;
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
