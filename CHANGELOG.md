# Changelog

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
