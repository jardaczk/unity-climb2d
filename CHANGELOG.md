# Changelog

## [1.0.3] - 2026-12-09

### Changed
- `ClimbPathFollower.CanGrab` refuses a path whose component is switched off, so a level can keep a chain unclimbable (lashed up) and switch it on later.

## [1.0.2] - 2026-12-09

### Added
- `ChainGenerator2D.midAnchors`: anchors along the chain, each pinned to the spline's inner knot nearest to it (knots without one only bend the chain). The chain is pinned to each one and stays a single climb path, so a climber passes the anchors without letting go; a chain can sag between wall eyes or bend round corners.

## [1.0.1] - 2026-12-09

### Fixed
- `ChainGenerator2D` aligns segments by a rotation about Z only. The 3D `LookAt` turned the links of a chain running leftwards 180° about Y, so the drawing and the 2D hinge pointed opposite ways and the chain fell apart.

## [1.0.0] - 2026-07-13

### Added
- Initial release, extracted and refactored from the BelialTest project.
- `RigidClimbPath2D` (SpriteShape-based ladders, trunks, poles) with world-space spline conversion supporting rotation and scale.
- `SegmentedClimbPath2D` + `ClimbSegment2D` (physics ropes and chains).
- `ChainGenerator2D` spline chain generator with undo support, infinite-loop guard, reference-based segment cleanup and auto-regeneration on spline edits.
- `ClimbPathFollower` reusable traversal helper with configurable physics tunables.
- `IClimbPath2D` interface with `ClimbPathKind` (Rigid / Segmented).
- Custom inspectors with multi-object editing.
- Climb Demo sample (prefabs, sprites, SpriteShape profile).
- Edit-mode tests for `ClimbPathFollower`.
