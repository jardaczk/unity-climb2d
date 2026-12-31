# Demondragon Climb2D

2D climbing system for Unity — ladders, ropes, chains and chain bridges for action platformers.

- **RigidClimbPath2D** — climbable path for rigid constructions (ladder, trunk, pole) visualised by a SpriteShape. The SpriteShape spline is converted to a `UnityEngine.Splines.Spline` evaluated in world space (rotation and scale supported).
- **SegmentedClimbPath2D** — climbable path composed of physics-driven segments (rope, chain). Segments sway on hinge joints; the player can shimmy along them.
- **ChainGenerator2D** — editor-time generator that instantiates a chain of `HingeJoint2D` segment prefabs along a spline. Used both for ropes/chains and for chain bridges (bridges need no climb path component — the player walks on top). Supports undo, auto-regeneration on spline edits, optional joint breaking and sprite sorting.
- **ClimbSegment2D** — one physical link of a segmented path; tracks its `t` range on the whole path.
- **ClimbPathFollower** — plain serializable class with the generic traversal logic: grab the nearest point, hold a clamped position `t`, convert world-space climb speed to `t`-space, query travel direction, and push physics impulses (hang weight, sway, grab/leave pulses) into segmented paths. Embed it in your character controller and feed it your input.

## Installation

Package Manager → **Add package from git URL…**

```
https://github.com/jardaczk/unity-climb2d.git
```

or add to `Packages/manifest.json`:

```json
"eu.demondragon.climb2d": "https://github.com/jardaczk/unity-climb2d.git"
```

Requires Unity 6000.0+. Dependencies (`com.unity.splines`, `com.unity.2d.spriteshape`, `com.unity.mathematics`) resolve automatically.

## Quick start

1. Import the **Climb Demo** sample (Package Manager → Samples) for ready-made ladder, rope and chain-bridge prefabs.
2. **Ladder / pole**: draw the shape with a `SpriteShapeController`, add `RigidClimbPath2D` and an `EdgeCollider2D` on a dedicated "climbable" layer.
3. **Rope / chain**: add `ChainGenerator2D` + `SplineContainer`, assign segment prefabs (with `ClimbSegment2D`) and a start anchor `Rigidbody2D`, draw the spline and press **Generate**. Add `SegmentedClimbPath2D` on the root.
   A chain hung on several eyes: give the spline a knot at each eye and put the eyes' `Rigidbody2D`s (kinematic, each with a `HingeJoint2D`) into `midAnchors`; each is pinned to the inner knot nearest to it, and knots without an eye only bend the chain (a sag). The chain stays one climb path, so the climber passes the eyes.
4. **Chain bridge**: same generator, walkable segment prefabs, static anchors on both ends — no climb path component needed.
5. In your character controller:

```csharp
ClimbPathFollower follower = new();

// detection (e.g. when the action key is pressed)
var path = ClimbPathFollower.Detect(grabPoint, radius: .75f, climbableLayerMask);
if (ClimbPathFollower.CanGrab(path, grabPoint))
    follower.Attach(path, grabPoint);

// FixedUpdate while climbing
follower.Evaluate(out Vector3 pos, out float angle);
float deltaT = follower.StepDeltaT(Time.fixedDeltaTime);
Vector2 axis = follower.TravelDelta(deltaT);          // dominant axis for input mapping
if (input > 0 && !follower.AtEnd) follower.MoveBy(deltaT);
follower.ApplyHangWeight();                           // ropes only, no-op on ladders
rb.MovePosition(pos - anchorOffset);

// leaving
follower.AddInputImpulse(-inputDir, follower.inputPulseScale);
follower.Detach();
```

Tunables (`climbSpeed`, `hangWeightForce`, pulse scales, sway) are public fields on `ClimbPathFollower` — mark a field `[SerializeField] ClimbPathFollower follower;` to tune them in the inspector.

## Notes

- Climb paths are parametrised by `t` in 0..1; `StartLimit`/`EndLimit` keep the grab range away from the ends (configured in metres on each path component).
- `IClimbPath2D` is the extension point — implement it to make anything climbable.
- The sample assets keep their original GUIDs; do not import the sample into a project that already contains these assets.
