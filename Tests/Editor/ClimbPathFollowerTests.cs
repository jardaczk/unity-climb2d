using NUnit.Framework;
using UnityEngine;

namespace DemonDragon.Climb2D.Tests
{
	/// <summary>
	/// Primocary stub: svisla cesta z (0,0) do (0,10), limity 0.1 / 0.9.
	/// </summary>
	class StubClimbPath : IClimbPath2D
	{
		public const float Length = 10f;
		public bool Activated { get; private set; }
		public bool Deactivated { get; private set; }

		public ClimbPathKind Kind => ClimbPathKind.Rigid;
		public float StartLimit => 0.1f;
		public float EndLimit => 0.9f;
		public Collider2D ActiveCollider => null;

		public void Activate() => Activated = true;
		public void Deactivate() => Deactivated = true;
		public float GetLength() => Length;
		public Vector3 EvaluatePosition(float t) => new(0, t * Length, 0);

		public void Evaluate(float t, out Vector3 position, out float angle)
		{
			position = EvaluatePosition(t);
			angle = 0;
		}

		public void GetNearestPoint(Vector3 point, out Vector3 nearest, out float t)
		{
			t = Mathf.Clamp01(point.y / Length);
			nearest = EvaluatePosition(t);
		}

		public void DebugDraw() { }
	}

	public class ClimbPathFollowerTests
	{
		ClimbPathFollower follower;
		StubClimbPath path;

		[SetUp]
		public void SetUp()
		{
			follower = new ClimbPathFollower();
			path = new StubClimbPath();
		}

		[Test]
		public void Attach_ActivatesPath_AndGrabsNearestT()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			Assert.IsTrue(path.Activated);
			Assert.IsTrue(follower.IsAttached);
			Assert.AreEqual(0.5f, follower.T, 1e-5f);
		}

		[Test]
		public void Attach_ClampsGrabPointToLimits()
		{
			follower.Attach(path, new Vector3(0, 0, 0)); // t = 0 -> clamp na StartLimit
			Assert.AreEqual(path.StartLimit, follower.T, 1e-5f);
		}

		[Test]
		public void T_IsClampedToPathLimits()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			follower.T = 2f;
			Assert.AreEqual(path.EndLimit, follower.T, 1e-5f);
			follower.T = -1f;
			Assert.AreEqual(path.StartLimit, follower.T, 1e-5f);
		}

		[Test]
		public void AtStart_AtEnd_ReflectLimits()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			Assert.IsFalse(follower.AtStart);
			Assert.IsFalse(follower.AtEnd);
			follower.T = 1f;
			Assert.IsTrue(follower.AtEnd);
			follower.T = 0f;
			Assert.IsTrue(follower.AtStart);
		}

		[Test]
		public void StepDeltaT_ConvertsWorldSpeedToTSpace()
		{
			follower.climbSpeed = 2f;
			follower.Attach(path, new Vector3(0, 5, 0));
			// 2 world jednotky/s na ceste dlouhe 10 => 0.2 t/s
			Assert.AreEqual(0.2f * 0.5f, follower.StepDeltaT(0.5f), 1e-5f);
		}

		[Test]
		public void MoveBy_AdvancesT()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			follower.MoveBy(0.2f);
			Assert.AreEqual(0.7f, follower.T, 1e-5f);
		}

		[Test]
		public void TravelDelta_ReturnsDirectionAlongPath()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			Vector2 delta = follower.TravelDelta(0.1f);
			Assert.AreEqual(0f, delta.x, 1e-5f);
			Assert.AreEqual(2f, delta.y, 1e-5f); // pozice(0.6) - pozice(0.4) = 2 world jednotky
		}

		[Test]
		public void Detach_DeactivatesPath()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			follower.Detach();
			Assert.IsTrue(path.Deactivated);
			Assert.IsFalse(follower.IsAttached);
		}

		[Test]
		public void CanGrab_RespectsLimits()
		{
			Assert.IsTrue(ClimbPathFollower.CanGrab(path, new Vector3(0, 5, 0)));
			Assert.IsFalse(ClimbPathFollower.CanGrab(path, new Vector3(0, 0, 0)));   // pod StartLimit
			Assert.IsFalse(ClimbPathFollower.CanGrab(path, new Vector3(0, 10, 0)));  // nad EndLimit
			Assert.IsFalse(ClimbPathFollower.CanGrab(null, Vector3.zero));
		}

		[Test]
		public void AddImpulse_OnRigidPath_IsNoOp()
		{
			follower.Attach(path, new Vector3(0, 5, 0));
			Assert.DoesNotThrow(() => follower.AddImpulse(Vector2.one));
			Assert.DoesNotThrow(() => follower.ApplyHangWeight());
			Assert.DoesNotThrow(() => follower.ApplySway(1f));
		}
	}
}
