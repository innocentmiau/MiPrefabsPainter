# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.1.0] - 2026-07-28

### Added

- **Palettes**: named sets of prefabs, each with its own weights and its own
  selection. Switching palettes switches the whole brush, so a scene can keep one
  palette per biome. New, duplicate, rename and delete from the window.
- **Weighted** pick order, rolling against a per prefab weight edited on the
  thumbnail. Each cell shows the share that weight works out to across the
  selection.
- **Yaw modes**. The Randomize Yaw toggle became a three way choice: Keep Prefab,
  Random, or **Face Target**, which turns every painted instance to look at an
  assigned scene object. Built for crowds, where a hundred people all need to face
  the same stage.
- **Yaw Offset**, an extra spin applied after the yaw, for models whose forward
  axis is not `+Z`, or set to 180 to face away from the target.
- **Along Stroke** yaw mode, turning each instance to follow the direction the
  brush is travelling. With Sequential pick order and a matched Stroke Spacing it
  lays a fence or a wall run in one drag.
- **Random Tilt**, a random lean away from the face in a random direction around
  it, so a scatter of rocks and debris stops looking machine placed.
- **Sit On Surface**, seating instances by the bottom of their renderers instead
  of by their pivot. Measured after rotation and scale, so it stays correct for
  tilted and randomly scaled instances.
- **Shift+scroll** resizes the brush in the Scene view and **Ctrl+Shift+scroll**
  changes its density. A bare scroll wheel is still the camera zoom.
- **Ghost preview**: the prefab about to be painted is drawn under the cursor as a
  translucent silhouette, rotated and seated exactly as the real instance will be.
  Skinned meshes included, so a crowd of characters previews properly. Turn it off
  with **Show Ghost**.
- **Non-uniform random scale**. Randomize Scale gained a **Uniform** toggle; with
  it off, Min and Max become per axis Vector3 fields and each axis rolls on its
  own.

- **Min Distance**: instances refuse to spawn closer than a set world distance to
  one another, checked against both the current stroke and instances painted
  earlier. A second brush ring shows the distance.
- **Slope Range**: a min/max band on the angle between world up and the hit face,
  so one stroke can cover floors but skip walls, or the other way round. The brush
  ring turns grey on a face outside the range.
- Multi-select in the palette. Ctrl click adds a prefab to the selection, Shift
  click takes a range, and **All** / **None** buttons select or clear everything.
  With several prefabs selected the brush picks between them with equal odds.
- **Pick Order**: Random shares a multi prefab selection at equal odds, Sequential
  cycles it in palette order for a perfectly even spread. A stroke always opens on
  the first selected prefab.

- **Foliage filling**. A new Foliage section turns **Density** from an amount to
  add into a target for the ground under the brush, measured in instances per
  square metre the way Unreal's foliage tool does it. Each dab counts what is
  already there and adds only the shortfall, so painting over ground that is
  already full adds nothing, and resizing the brush covers more ground at the same
  spacing instead of packing tighter. Only instances of the prefabs currently
  selected count toward the target, so grass is not held back by rocks painted
  earlier, while **Min Distance** still keeps its distance from everything.
- **Erase Density**, the counterpart of filling. While filling is on the eraser
  thins a patch down to that density instead of clearing it, choosing which
  instances go at random across the brush so the patch reads as getting sparser
  rather than as a hole bored through the middle. 0 clears the brush as before.
  Thinning acts on the selected prefabs only, the same accounting filling uses.
- The lattice is drawn in the Scene view while filling, and the brush is outlined
  as the stepped rim of the cells it will actually fill rather than as a smooth
  circle sampled on a grid, so what is on screen is what lands.
- **Max Ghosts**, how many silhouettes the preview may draw at once. It was a
  hard coded number, which is the wrong shape for something that trades preview
  completeness against the weight of the prefabs being painted.
- The debug report gained a cell occupancy section. Instances per cell is the check
  that catches filling gone wrong, since one per cell is the whole contract, and it
  cannot be fooled by pairs that happen to land further apart than the spacing.
- A **Debug** section records a painting session to a text file: the settings
  behind it, every dab and the counts it decided from, every candidate point and
  which rule took it or turned it down, and which placed instances ended up closer
  together than the spacing should have allowed.
- **Scope Root**, the subtree the tool scans for instances that are already
  placed. Point it at the parent everything painted lives under and the scan stops
  being a walk over the whole scene. Stored as a `GlobalObjectId` so it survives a
  restart, with a **Rescan** button for instances added by hand.
- The ghost preview follows the shortfall while filling, so ground already at its
  target density draws no ghosts at all. Sweeping the brush shows exactly where
  there is still work to do.
- **Select** mode. Painting claims the default control so ordinary clicks cannot
  change the selection, which is exactly why reaching into the hierarchy needs a
  mode of its own. Clicking selects the prefab root rather than the mesh child the
  ray landed on; dragging sweeps props into the selection, and Ctrl toggles.
- **Replace** mode. Swaps painted instances for whichever prefab the brush would
  paint, keeping position, rotation, scale, parent and sibling index. Placement
  settings are deliberately not reapplied, the arrangement you built is the point.
  Restricted to palette prefabs, and a prop that already is the replacement is
  left alone rather than rebuilt on every event of a drag.
- **Max Per Stroke**, a ceiling on how many instances one press-drag-release can
  create, at 500 by default. The scene view hint shows the running count while a
  stroke is going, and hitting the ceiling stops the stroke and reports once.

- **Brush presets**. A whole brush setup under one name, at the top of the options.
  **Basic Brush** and **Foliage Brush** ship with the tool and cannot be deleted;
  **Save** stores your own alongside them and **Delete** removes one. Change any
  option afterwards and the name goes back to **None (custom)**, worked out by
  comparison rather than remembered. The **Radius** is deliberately not part of a
  preset, nor are the Layer Mask, Scope Root, Parent, palette, or the Settings
  section.
- **Settings** section, for preferences about how the tool behaves rather than what
  it paints. Nothing in it is saved into or loaded from a brush, so it holds still
  while brushes are swapped underneath it.
- **Per Palette Setup**, moving Density, Yaw, Yaw Offset and the scale range onto
  the active palette instead of sharing them, so switching from grass to trees
  switches the brush setup with the prefabs. Turning it on copies whatever is in
  force, so the brush does not jump.
- **Ghost Detail**: Full, Bounds Only or Points Only, so a prefab too heavy to
  preview at full detail can still be previewed across the whole brush.
- **Grid Alignment**, anchoring the foliage lattice to the Scope Root's own axes
  instead of the world axes, which is what a rotated terrain wants. The root's
  scale is ignored on purpose, so the cell size stays a real world distance.
- **Erase On Lattice**, thinning by lattice cell rather than at random and leaving
  one instance per cell, so a patch can be thinned and filled again without
  drifting.
- **Fixed Seed** and **Seed**. Every stroke starts its random sequence from the
  same number, so the same stroke over the same ground places the same instances.
  While set, the ghost previews exactly what the click will place.
- **Realistic Area**, highlighting the ground the brush will actually reach instead
  of drawing a flat ring, following slopes and rises and stopping on the real edge
  of the surface.
- **Spawn Only In Meshes**, on by default, with **Force Full Density** under it for
  when the brush is much wider than what it is painting.
- **Notification Time**. The scene view reports what a stroke placed, including
  when it placed nothing, fading out over its last second.

### Fixed

- Foliage filling piled instances on top of each other. The shortfall was worked
  out over the whole brush and then spent by scattering uniformly across it, so a
  brush lying half over planted ground and half over bare ground still reported a
  shortfall and spent it on both halves. Nothing stopped the ones landing on the
  planted half, because Min Distance defaults to 0 and a density is an average
  that says nothing about where inside the brush the free space is.

  Filling now fills a **world anchored lattice** of cells of side `1/sqrt(density)`,
  one instance per cell, jittered inside its own cell rather than thrown anywhere
  in the brush. A cell either holds something or it does not, so a second pass over
  planted ground finds every cell taken and adds nothing. Because the lattice is
  anchored to the world and not to the brush, moving the brush does not shift it.
- Filling refilled cells that were already occupied. Cell identity carried a
  quantised height alongside the two lattice coordinates, which put a hard boundary
  at every multiple of the level size. Ground sitting exactly on one of them, `y=0`
  being the obvious case, landed on either side of it by a rounding error: a
  candidate at `y=0` took level `0` while the instance already standing there at
  `y=-1e-7` took level `-1`, so its cell read as free forever. Only the spacing
  check stood between that and a pile. Instances are now matched to the surface by
  their distance from the face, which has no boundary to fall either side of.
- Whether a cell at the rim of the brush was offered depended on where inside it
  the jitter happened to land, so edge cells came and went between frames and the
  ring drawn on screen was not the set of cells that would be filled. Membership is
  now decided by the cell's own centre, and the sampler and the gizmo share that
  one test.
- Cell jitter could push an instance over its own cell boundary at full strength,
  leaving it filed under a neighbouring cell.
- The ghost preview showed a stripe down the middle of a foliage brush rather than
  the brush. Its ceiling was spent on the first cells in scan order, and scan order
  walks one column at a time. Past the ceiling the preview now steps evenly through
  the free cells, so it thins out across the whole brush instead of stopping part
  way across it. Free cells are also worked out before any raycasting, so the
  raycasts only go to cells that will be used.
- **Cell Jitter** controls how far inside its cell an instance may wander, and
  **Auto Spacing** derives the minimum distance from the cell size and that jitter,
  so it catches neighbouring cells that both jittered towards their shared border
  without ever rejecting a cell the lattice offered.

- The ghost preview showed a single instance of the first selected prefab at the
  centre of the brush, whatever the brush was actually about to do. It now
  previews the whole dab: every scattered point the brush would fill, minus the
  ones the slope range and Min Distance would reject, each carrying whichever
  prefab the pick order would reach for, with the real random yaw, tilt and scale.
  A fixed random seed keeps it from shimmering, and the sequence the real
  placement draws from is saved and restored around it.
- `SceneMeshIndex` rebuilt the scene mesh list once per dab, because painting
  fires a hierarchy change on every dab. The rebuild is now held back for the
  duration of a stroke, during which painted meshes are appended directly, and
  happens once when the stroke ends.

- The eraser radius and **Min Distance** could not see painted instances without a
  collider, because both went through `Physics.OverlapSphere` alone. A new
  `PaintedInstanceIndex` tracks the roots the painter puts down and is consulted
  alongside physics, so a radius sweep no longer skips collider free props. The
  index is maintained incrementally and only rescans the scene after a domain
  reload, a scene open or an undo.

- Instances could be placed **past the edge of the ground**, standing in mid air. A
  scattered point that found no surface fell back to the plane of the face instead
  of being dropped. Now governed by Spawn Only In Meshes, on by default.
- Foliage thinning **was not random**. When free cells outnumbered the sample
  budget it took every Nth cell of a list built column by column, laying the
  survivors out in visible diagonal chains that no amount of Cell Jitter could
  hide. Now drawn uniformly at random.
- Raising the foliage **Density** multiplied the work without changing the result.
  Every cell under the brush was enumerated to pick a handful, so a density of 100
  did a hundred times the work for an identical preview. Cost no longer scales with
  density.
- Holding the mouse at **Max Per Stroke** kept sampling a full dab per event and
  discarding it. The ceiling is now checked before any work is done, and the
  sampler is told what the stroke has left rather than the whole ceiling.
- The **mesh fallback** swept every `MeshFilter` in the scene on every ray that
  missed, including every prefab ever painted. It now skips meshes carrying a
  collider, which physics has already answered for.
- The foliage **lattice gizmo** issued four immediate mode draw calls per cell,
  every shared edge twice over. It is drawn as spans now, two batched calls for the
  whole lattice.
- Brush gizmos were computed on every event, including those where nothing is
  drawn.

### Changed

- The full placement, rolls included, now resolves through
  `SurfaceOrientation.Solve` into a `PlacementPose` that both the real instance
  and the ghost consume, so the preview and the result cannot diverge.
- Removed the per call allocations from the paths that run per scattered sample:
  the neighbour check uses a shared collider buffer, and the seating measurement
  and the mesh registration use pooled component lists.
- The painted instance index is a spatial hash grid rather than a flat list, so
  "what is already near this point" costs a few cell lookups instead of a walk
  over every painted object. Min Distance and the eraser get the same speedup.
- The `Editor` assembly is organised into folders by responsibility, each with a
  namespace to match: `Configuration`, `Surfaces`, `Indexing`, `Placement`,
  `Sampling`, `Painting`, `UI` and `Diagnostics`. File GUIDs were preserved, so
  nothing in a scene loses its reference.
- The mode buttons moved to their own toolbar row and share its width, so four
  modes survive a narrow docked window.
- Ctrl flips to the eraser and back from any mode except Select, where it adds to
  the selection instead. **Paint On Drag** and **Stroke Spacing** now apply only to
  painting, so sweeping the eraser, the selector or the replacer always works.
- Target gathering under the brush moved into `PaintedRootCollector`, shared by
  the eraser and the replacer.
- The window is organised into collapsible **Palette**, **Surface**,
  **Orientation**, **Brush** and **Output** sections, drawn the way the built in
  windows draw theirs. Open and closed state is per user and survives restarts.
- Package renamed to `com.andreleandrodev.miprefabspainter`, assembly renamed to
  `Andreleandrodev.MiPrefabsPainter.Editor`.
- Mesh fallback is much cheaper. The scene `MeshFilter` list is cached and only
  rebuilt on hierarchy changes instead of being gathered on every cursor move and
  every scatter sample, mesh bounds are tested before the vertex and index buffers
  are copied, and the cursor raycast is reused between Layout and Repaint rather
  than run twice per frame.
- The eraser and Min Distance now recognise prefabs from every palette, not just
  the one currently selected.
- **Sit On Surface** measures the oriented renderer box instead of the world axis
  aligned one, so rotated and tilted props are seated by their real extent rather
  than by a larger enclosing box. The ghost preview uses the same measurement.
- The deterministic half of the placement rotation moved into
  `SurfaceOrientation.ResolveRotation`, shared by the real placement and the
  ghost, so the preview cannot drift from what actually lands.

- A whole paint or erase stroke now collapses into a single undo step instead of
  one step per instance.
- The eraser is no longer paced by **Stroke Spacing**, it clears everything the
  sweep passes over.

- The ghost preview keeps its resolved dab and redraws it, instead of resampling
  and re-raycasting the whole thing on every repaint.
- `Configuration` no longer reaches up into `Indexing` or `Sampling`; the index
  watches for Scope Root changes rather than being pushed to.
- Options that depend on a switch are indented under it and shown only when it is
  on. Options decided elsewhere state the value and its source instead of greying
  out, so the two fields once both called **Density** can be told apart.
- The spatial index compacts on stroke end, and rebuilds when the brush radius
  drifts far from the size its cells were chosen for.

### Removed

- **Randomize Yaw** toggle, replaced by the **Yaw** mode dropdown. Existing setups
  land on Random, which is what the toggle defaulted to.
- **Random From Palette**, replaced by selecting several prefabs in the palette.
- The **Active Prefab** object field, replaced by the palette selection.

## [1.0.0] - 2026-07-27

### Added

- Initial release.
- Scene view prefab brush that places instances on the surface under the cursor,
  rotated to the face they land on.
- Surface raycasting against colliders, with a raw `MeshFilter` fallback and a
  cached triangle raycaster for geometry without colliders.
- Alignment options: align to face, normal blend, surface offset, random yaw and
  random scale range.
- Brush radius and density, with every scattered point re-cast against the
  surface so instances follow the geometry.
- Stroke painting on drag with a configurable minimum spacing between dabs.
- Random pick from the palette for mixed scatter.
- Eraser mode, reachable by holding Ctrl (Cmd on macOS), restricted to palette
  prefabs by default.
- Dockable palette window (**Tools > Mi Prefabs Painter**) with thumbnails, drag
  and drop, folder import and a per entry context menu.
- Scene view overlay toggle to arm the brush without the window open.
- Optional parent object for painted instances.
- Undo support for every placement and erase, including painting inside prefab
  mode. A whole stroke collapses into one undo step.
- Palette and placement options saved per project in
  `ProjectSettings/MiPrefabsPainter.asset`.
