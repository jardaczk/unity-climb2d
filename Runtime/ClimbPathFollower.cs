using UnityEngine;

namespace DemonDragon.Climb2D
{
	/// <summary>
	/// Genericka logika pohybu po IClimbPath2D: drzi aktualni pozici t, prevadi rychlost
	/// ve world space na posun v t, hlida limity a posila fyzikalni impulzy do segmentovych cest.
	/// Cteni vstupu a pohyb postavy zustava na volajicim.
	/// </summary>
	[System.Serializable]
	public class ClimbPathFollower
	{
		[Tooltip("Rychlost lezeni ve world jednotkach za sekundu")]
		public float climbSpeed = 1.5f;
		[Tooltip("Sila, kterou postava prubezne zatezuje segmentovou cestu (lano) smerem dolu")]
		public float hangWeightForce = 200f;
		[Tooltip("Nasobitel impulzu predaneho ceste z rychlosti postavy (napr. pri chyceni)")]
		public float velocityPulseScale = 100f;
		[Tooltip("Nasobitel impulzu predaneho ceste ze vstupu (napr. pri opusteni cesty)")]
		public float inputPulseScale = 100f;
		[Tooltip("Amplituda rozhoupani segmentove cesty pri vertikalnim lezeni")]
		public float swayAmplitude = 15f;
		[Tooltip("Frekvence rozhoupani segmentove cesty pri vertikalnim lezeni")]
		public float swayFrequency = 15f;

		public IClimbPath2D Path { get; private set; }
		public bool IsAttached => Path != null;

		float t;
		public float T
		{
			get => t;
			set => t = Path != null ? Mathf.Clamp(value, Path.StartLimit, Path.EndLimit) : value;
		}

		public bool AtStart => Path != null && T <= Path.StartLimit;
		public bool AtEnd => Path != null && T >= Path.EndLimit;

		public void Attach(IClimbPath2D path, Vector3 nearPoint)
		{
			Path = path;
			Path.Activate();
			Path.GetNearestPoint(nearPoint, out _, out float nearestT);
			T = nearestT;
		}

		public void Detach()
		{
			Path?.Deactivate();
			Path = null;
		}

		/// <summary>Posun v t za jeden krok pri climbSpeed (deltaTime typicky Time.fixedDeltaTime).</summary>
		public float StepDeltaT(float deltaTime) => climbSpeed / Path.GetLength() * deltaTime;

		public void Evaluate(out Vector3 position, out float angle) => Path.Evaluate(T, out position, out angle);

		/// <summary>Smer pohybu po ceste v okoli aktualni pozice (urceni dominantni osy / revert vstupu).</summary>
		public Vector2 TravelDelta(float deltaT) => Path.EvaluatePosition(T + deltaT) - Path.EvaluatePosition(T - deltaT);

		public void MoveBy(float deltaT) => T += deltaT;

		/// <summary>Fyzikalni impulz do aktivniho segmentu (ma efekt jen u Segmented cest).</summary>
		public void AddImpulse(Vector2 force)
		{
			if (Path == null || Path.Kind != ClimbPathKind.Segmented || !Path.ActiveCollider) return;
			Path.ActiveCollider.attachedRigidbody.AddForce(force, ForceMode2D.Force);
		}

		public void AddVelocityImpulse(Vector2 velocity) => AddImpulse(velocity * velocityPulseScale);
		public void AddInputImpulse(Vector2 inputDirection, float scale) => AddImpulse(inputDirection * scale);

		/// <summary>Prubezne zatizeni lana vahou postavy - volat z FixedUpdate.</summary>
		public void ApplyHangWeight()
		{
			if (Path == null || Path.Kind != ClimbPathKind.Segmented || !Path.ActiveCollider) return;
			Path.ActiveCollider.attachedRigidbody.AddForceY(-hangWeightForce, ForceMode2D.Force);
		}

		/// <summary>Rozhoupani cesty pri vertikalnim lezeni - volat z FixedUpdate s Time.time.</summary>
		public void ApplySway(float time)
		{
			if (Path == null || Path.Kind != ClimbPathKind.Segmented || !Path.ActiveCollider) return;
			Path.ActiveCollider.attachedRigidbody.AddForceX(Mathf.Sin(time * swayFrequency) * swayAmplitude, ForceMode2D.Force);
		}

		/// <summary>Najde lezeci cestu v okoli bodu.</summary>
		public static IClimbPath2D Detect(Vector2 point, float radius, LayerMask layerMask, bool requireEdgeCollider = true)
		{
			Collider2D coll = Physics2D.OverlapCircle(point, radius, layerMask);
			if (coll == null) return null;
			if (requireEdgeCollider && coll is not EdgeCollider2D) return null;
			IClimbPath2D path = coll.GetComponent<IClimbPath2D>();
			path ??= coll.GetComponentInParent<IClimbPath2D>();
			return path;
		}

		/// <summary>Overi, ze bod je v uchopitelnem rozsahu cesty (mezi limity).</summary>
		public static bool CanGrab(IClimbPath2D path, Vector3 point)
		{
			if (path == null) return false;
			// A path switched off (a chain still lashed up) can't be grabbed; the colliders stay for the swing.
			if (path is Behaviour behaviour && !behaviour.isActiveAndEnabled) return false;
			path.Activate();
			path.GetNearestPoint(point, out _, out float nearestT);
			return nearestT > path.StartLimit && nearestT < path.EndLimit;
		}
	}
}
