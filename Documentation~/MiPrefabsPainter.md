# Mi Prefabs Painter

Mi Prefabs Painter is an editor-only tool that paints prefabs onto the surface you
are looking at in the Scene view. Instead of dragging a prefab into the hierarchy
and rotating it by hand, you aim at a wall, a ramp or a ceiling and click: the
instance lands on the point under the cursor, standing on the face it hit.

## How it works

Every time the Scene view is drawn while the brush is armed, a ray is cast from
the mouse cursor into the scene. Colliders are tried first because they are cheap
and exact. When nothing was hit and **Mesh Fallback** is on, the raw `MeshFilter`
geometry in the scene is walked instead, which lets you paint on meshes that have
no collider at all. That fallback needs **Read/Write** enabled on the mesh import
settings, and the vertex and triangle arrays of each mesh are read once and cached
until the project changes.

The ray produces a point and a face normal. The normal is what makes placement
feel right: the instance is rotated so its up axis matches the face, blended
towards world up by the **Normal Blend** slider, then optionally spun around that
axis and scaled. **Surface Offset** finally pushes it along the normal, which is
useful for props whose pivot is not at their base.

With a **Radius** above zero, one dab becomes several. Points are scattered on the
tangent plane of the center hit and each one is re-cast onto the surface, so a
scatter across uneven ground follows the ground instead of floating on a flat disc.

## Using Mi Prefabs Painter

1. Open the window from **Tools > Mi Prefabs Painter**.
2. Fill the palette: drag prefabs or a whole folder onto the drop area, or select
   prefabs in the Project window and press **Add Selected**.
3. Click a thumbnail to paint just that prefab. **Ctrl click** adds more prefabs
   to the selection and **Shift click** takes a range. When several are selected
   the brush picks between them with equal odds, so a 2 prefab selection is a
   50/50 split and a 4 prefab selection is 25 percent each. **All** and **None**
   next to the Painting label select the whole palette or clear the selection.
   Right click a thumbnail for **Select Only**, **Toggle In Selection**, **Ping In
   Project** or **Remove**.
4. Arm the brush with **Painting: ON** in the window toolbar, or with the
   **Paint** toggle in the Scene view overlay.
5. Aim at a surface. The ring marks where instances land and the pin marks which
   way up they will stand.
6. Click to place one dab, or hold and drag to paint a stroke. Alt is left alone,
   so orbiting the camera still works while the brush is armed.
   **Shift+scroll** resizes the brush and **Ctrl+Shift+scroll** changes its
   density, both without leaving the Scene view. A bare scroll wheel stays as the
   camera zoom.
7. Hold **Ctrl** (**Cmd** on macOS) to erase, or press the **Erase** mode button
   to keep the eraser active and hold the modifier to paint instead.

Everything the tool does goes through `Undo`, including painting inside prefab
mode, so a stroke can always be reverted.

## Brushes

A **brush** is a whole setup under one name, shown at the top of the options.
Picking one sets every option below it in a single step. Two ship with the tool
and cannot be deleted: **Basic Brush** for placing props by hand, and **Foliage
Brush** for covering ground. **Save** stores the current options under a name of
your own, **Delete** removes one of yours, and changing any option afterwards puts
the name back to **None (custom)**.

The **Radius** is deliberately not part of a brush, since it changes constantly
while working. Neither are the things that belong to the scene rather than to the
brush, the **Layer Mask**, **Scope Root**, **Parent** and the palette itself, nor
anything in the **Settings** section.

**Per Palette Setup**, above the sections, moves **Density**, **Yaw**, **Yaw
Offset** and the scale range onto the active palette instead of sharing them, so
switching from grass to trees switches the brush setup with the prefabs.

## Settings reference

### Surface

|Setting|Description|Default|
|---|---|---|
|**Layer Mask**|Layers the paint ray is allowed to hit.|Everything|
|**Sit On Surface**|Seat the instance by the bottom of its renderers instead of by its pivot.|Off|
|**Surface Offset**|Push the instance along the face normal after placing it.|`0`|
|**Slope Range**|Which faces accept paint, as the angle between world up and the face.|`0` to `180`|

### Orientation

|Setting|Description|Default|
|---|---|---|
|**Align To Face**|Rotate the instance so its up axis matches the face it was painted on.|On|
|**Normal Blend**|`0` keeps the prefab upright, `1` fully matches the face.|`1`|
|**Yaw**|What decides the spin around the face: Keep Prefab, Random, Face Target or Along Stroke.|Random|
|**Face Target**|Scene object instances turn towards in Face Target mode.|None|
|**Yaw Offset**|Extra spin in degrees applied after the yaw above.|`0`|
|**Random Tilt**|Largest random lean away from the face, in degrees.|`0`|
|**Randomize Scale**|Multiply the prefab scale by a random factor per instance.|Off|
|**Uniform**|One roll for all three axes, instead of one roll per axis.|On|
|**Min** / **Max**|Bounds of that random scale factor, per axis when Uniform is off.|`0.9` / `1.1`|

### Brush

|Setting|Description|Default|
|---|---|---|
|**Radius**|World radius of the brush. `0` places a single instance under the cursor.|`0`|
|**Density**|How many instances one dab scatters inside the radius.|`1`|
|**Min Distance**|Smallest allowed world distance between two painted instances.|`0`|
|**Pick Order**|How the brush walks a multi prefab selection: Sequential, Random or Weighted.|Random|
|**Paint On Drag**|Keep painting while the mouse is held down and moved.|On|
|**Max Per Stroke**|Ceiling on how many instances one gesture can create. `0` removes it.|`500`|
|**Stroke Spacing**|Minimum world distance between two dabs of the same stroke.|`1`|
|**Erase Palette Only**|Restrict the eraser to prefabs that are in the palette. Ignored while filling, which thins the selected prefabs instead.|On|

### Foliage

|Setting|Description|Default|
|---|---|---|
|**Fill To Density**|Treat Density as a target for the ground under the brush instead of an amount to add.|Off|
|**Density**|Instances per square metre to fill up to.|`2`|
|**Erase Density**|Instances per square metre the eraser leaves standing.|`0`|
|**Erase On Lattice**|Thin by lattice cell instead of at random, leaving one instance per cell.|Off|
|**Cell Jitter**|How far inside its own cell an instance may wander.|`0.75`|
|**Auto Spacing**|Derive the minimum distance from the cell size and the jitter.|On|
|**Grid Alignment**|What the lattice is anchored to: World or Scope Root.|World|
|**Scope Root**|Object whose children are scanned for instances already placed.|None|

### Settings

Preferences about how the tool behaves rather than about what it paints. Nothing
here is saved into or loaded from a brush, so it holds still while brushes are
swapped underneath it.

|Setting|Description|Default|
|---|---|---|
|**Mesh Fallback**|Raycast `MeshFilter` geometry when nothing with a collider was hit.|On|
|**Spawn Only In Meshes**|Only place where the brush actually finds a surface.|On|
|**Force Full Density**|Keep throwing points at the brush until the density is met, within a fixed budget of tries.|Off|
|**Realistic Area**|Highlight the ground the brush will actually reach instead of drawing a flat ring.|Off|
|**Show Ghost**|Preview the prefab under the cursor as a translucent silhouette.|On|
|**Max Ghosts**|How many silhouettes the preview may draw at once.|`160`|
|**Ghost Detail**|How much of each instance the preview draws: Full, Bounds Only or Points Only.|Full|
|**Fixed Seed**|Start every stroke's random sequence from the same number.|Off|
|**Seed**|The number every stroke starts from.|`20260728`|
|**Notification Time**|How long the scene view says what a stroke placed, in seconds.|`3`|

### Parent

The **Parent** field parents every painted instance under a scene object, which
keeps the hierarchy tidy. It is remembered for the editor session and resets when
you enter Play mode.

## Facing a target

Set **Yaw** to **Face Target** and assign a scene object, and every instance is
turned to look at it as it is painted. This is for crowds: paint a hundred people
across a plaza and they all face the stage, without touching a single rotation by
hand.

Only the spin around the face changes. The direction to the target is flattened
onto the plane of the face the instance landed on, so a person painted on a ramp
still stands on the ramp while facing the target. When the target sits directly
above or below a placement point there is no direction to turn towards, and that
instance keeps its prefab rotation.

If the model's forward axis is not `+Z`, correct it once with **Yaw Offset**
rather than re-authoring the prefab. `180` turns the whole thing into a face away
from the target.

The target is a scene reference, so like **Parent** it is remembered for the
editor session and clears when you enter Play mode.

## The ghost preview

While the brush is armed the prefab that is about to be painted is drawn under the
cursor as a translucent silhouette, rotated and seated exactly as the real
instance will be. It is a flat colour rather than the prefab's own materials, so
it never reads as something already in the scene, and it does not write depth, so
it never hides the surface you are aiming at.

It previews the whole dab, not one object. With a **Radius** and a **Density** of
four you see four ghosts scattered across the brush, on the same points the click
would fill, each carrying whichever prefab the **Pick Order** would reach for.
Points that the slope range or **Min Distance** would reject are missing from the
preview, because they would be missing from the result.

The random parts are previewed too. The ghost runs under a fixed random seed, so
Random Yaw, Random Tilt and Randomize Scale show a real, representative outcome
that holds still instead of shimmering a fresh roll under the cursor every frame.
The exact roll you get on click will differ; the spread, the count, the variety
and the range of variation will not.

Everything goes through the same code as a real placement: the same
`BrushSampler`, the same `PlacementFilter`, the same `SurfaceOrientation.Solve`
producing the same `PlacementPose`, and the same `BoundsCorners` seating. The
preview cannot drift away from what lands because there is only one
implementation. The random sequence is saved and restored around the preview, so
drawing a ghost never disturbs the rolls the real placement will make.

Skinned meshes are included, so a crowd of characters previews properly.

**Max Ghosts** caps how many silhouettes are drawn at once. Past that cap the
preview steps evenly through the cells rather than filling the first ones it finds,
so it thins out across the whole brush instead of covering part of it and stopping.
Lower it for heavy prefabs, raise it to preview a wide foliage brush in full, or
turn **Show Ghost** off entirely.

Turn **Show Ghost** off for very heavy prefabs.

## Following the stroke

Set **Yaw** to **Along Stroke** and every instance turns to face the direction the
brush is travelling. Combined with **Sequential** pick order and a **Stroke
Spacing** matched to the prop width, that is a fence, a wall run or a line of
bollards laid down in one drag.

The first instance of a stroke has no direction yet, because a single point does
not describe one, so it keeps its prefab yaw. The rest follow the travel between
the previous dab and this one.

## Sitting on the surface

Pivots are rarely where you want them. **Sit On Surface** measures the bottom of
the instance's renderers along the face normal and seats it there, so a prop whose
pivot is at its centre no longer sinks halfway into the ground.

The measurement runs after rotation and scale, so it stays correct for tilted and
randomly scaled instances. **Surface Offset** still applies on top, which is how
you sink something deliberately. Instances with no renderers are left on their
pivot.

## Selecting and replacing

Painting claims the Scene view's default control so that ordinary clicks paint
instead of changing the selection. That is what makes **Select** mode necessary:
it is the only way to reach into the hierarchy without first disarming the brush.
A click selects the outermost prefab root, not whichever mesh child the ray landed
on, so clicking a painted prop selects the prop. Dragging sweeps a row of them
into the selection, and Ctrl toggles one in or out.

**Replace** swaps painted instances for whichever prefab the brush would paint,
keeping position, rotation, scale, parent and sibling index. Placement settings
are deliberately not reapplied: the arrangement you already built is the thing
worth keeping, and only what is standing in it changes. It is restricted to
palette prefabs whatever **Erase Palette Only** says, because replacing something
the tool never painted would be a far bigger surprise than failing to. A prop that
already is the replacement is left alone, otherwise holding the brush over it
would rebuild it on every event of the drag.

Both act on the same set of targets under the brush that the eraser does, through
the same `PaintedRootCollector`, so **Radius** widens all three the same way.

Ctrl flips to the eraser and back from any mode except Select, where it means add
to the selection. **Paint On Drag** and **Stroke Spacing** apply to painting only,
so sweeping the eraser, the selector or the replacer always works regardless.

## The eraser

The eraser destroys whole prefab roots, never single child objects. By default
**Erase Palette Only** is on, which restricts it to prefabs that are in the
palette. That is what stops a wide eraser sweep from deleting the terrain or the
building you are decorating. Turn it off when you want the eraser to remove any
prefab instance it touches.

With a **Radius** of zero the eraser removes the instance directly under the
cursor. With a radius, it removes everything inside the sphere: colliders through
physics, and collider free instances through the painted instance index described
below.

## Foliage filling

By default each click adds instances, so clicking the same spot twice doubles up.
That is what you want for placing props deliberately. It is not what you want for
grass, and it is not how foliage tools work.

**Fill To Density** switches the brush over. **Density** stops being an amount to
add and becomes a target for the ground under the brush, in instances per square
metre.

### The lattice

Filling does not scatter. It fills a lattice of square cells of side
`1 / sqrt(density)`, one instance per cell, and each instance is jittered inside
its own cell rather than thrown anywhere in the brush. One per cell of that size
is exactly the requested density, which is what makes the number mean something.

The lattice is anchored to **world space**, not to the brush. Moving the brush
does not shift it, so the cells a first pass filled are the same cells a second
pass finds occupied, and a cell that holds something is skipped. That is what
stops painting over planted ground from piling instances on top of what is there.

Scattering uniformly cannot do this, and it is worth being precise about why. A
density is an average over the whole brush. A brush lying half over planted ground
and half over bare ground still reports a shortfall, correctly, and then spends it
by throwing points anywhere inside the brush, including on the half that was
already full. Cells have no such blind spot.

The lattice is drawn in the Scene view while filling, and the brush is outlined as
the stepped rim of the cells it will actually fill rather than as a smooth circle
that happens to be sampled on a grid. Whether a cell belongs to the brush is
decided by the cell's own centre, and the sampler and that outline share the one
test, so what is drawn is what lands.

A cell counts as taken when an instance of a selected prefab stands in it and lies
within a band of the face under the cursor. That band is a distance from the face,
not a quantised height: quantising put a hard boundary at every multiple of the
level size, and ground sitting exactly on one of them, `y = 0` being the obvious
case, fell to either side of it by a rounding error, which left cells reading as
free when they were not.

Measuring in instances per square metre rather than a count per brush also means
resizing the brush covers more ground at the same spacing, instead of packing the
same number of instances tighter. The Foliage section shows the resulting count
for the current brush next to the density field.

**Cell Jitter** decides how far inside its own cell an instance may wander: `0` is
a rigid lattice that reads as a grid, `1` lets instances in neighbouring cells
touch. **Auto Spacing** derives the minimum distance from the cell size and the
jitter, which catches the leftover case of two neighbours that both jittered
towards the border between them, and by construction can never reject a cell the
lattice offered and leave ground unfillable.

On ground the lattice lies in world X and Z. On a wall it lies in the two world
axes of that wall's plane, chosen from the face under the cursor, so filling works
off the horizontal too.

Only instances of the **prefabs currently selected** count toward the target. Grass
is therefore not held back by rocks painted over the same ground earlier, which is
the same per type accounting Unreal does. **Min Distance** is a separate question
and still keeps its distance from every painted instance, whatever it came from,
so nothing spawns inside anything else.

Filling needs a brush **Radius**, since a density has to be spread over an area.

### Thinning

**Erase Density** is the counterpart, and like Unreal's it is the density the
eraser *leaves behind* rather than an amount it takes away. At `0` the eraser
clears the brush the way it always has. Above `0` it thins: a patch painted at 8
per square metre, swept with an erase density of 3, comes back down to 3 and stops
there however long you hold the brush on it.

Which instances go is chosen at random across the brush rather than from the
middle outwards, so a thinned patch reads as getting sparser rather than as a hole
bored through the centre of it. Thinning acts on the selected prefabs only, the
same accounting filling uses.

Setting Erase Density at or above Density means the eraser never finds anything to
thin, and the Foliage section says so.

Turning **Auto Spacing** off hands the job back to **Min Distance** in the Brush
section. Set that large relative to the density and the target becomes
unreachable, since candidates keep being rejected for being too close to what is
already there. That is the correct outcome rather than a bug, and the same thing
happens in Unreal.

## Recording a session

The **Debug** section records a painting session to a text file next to the Assets
folder. Start it, reproduce whatever is going wrong, then stop.

The report holds the settings it ran under at both ends of the session, every dab
with the counts behind it, every candidate point with which rule took it or turned
it down, and finally every pair of instances placed during the session that ended
up closer together than the spacing should have allowed, worst first.

That last section is the useful one, and so is the tally above it. A report full of
`ALLOWED` with nothing under `Blocked, too close to the scene` means the spacing
rule was not rejecting anything, which is a different problem from it rejecting the
wrong things.

## Knowing what is already there

Filling is only as good as its count of what is already placed, and the honest way
to get that count is to read the scene. Reading all of it is expensive, so
**Scope Root** lets you say where painted content lives. Point it at the parent
everything sits under, `Terrain` for a hierarchy like `Terrain/Grass` and
`Terrain/Trees`, and the scan walks that subtree instead of the whole scene,
children of children included.

The root is stored as a `GlobalObjectId`, so unlike **Parent** it survives an
editor restart and does not need reassigning every session. **Rescan** re-reads it
on demand, which is what you want after adding instances by hand rather than with
the brush.

Instances are kept in a spatial hash grid rather than a list, so "what is already
near this point" costs a few cell lookups. That matters because filling asks the
question on every dab, and the ghost asks it on every repaint.

Leaving Scope Root empty still works and scans the whole scene. It is correct,
just slower.

## Finding what was painted

`Physics.OverlapSphere` is exact but only ever sees colliders, which used to leave
both the eraser and **Min Distance** blind to props that carry none.
`PaintedInstanceIndex` closes that gap by keeping its own list of the prefab roots
the painter has put down, and both checks now ask physics and the index.

The list is maintained incrementally. A full scan walks every transform in the
scene, and painting changes the hierarchy on every dab, so scanning on hierarchy
changes would have cost more than it saved. Instead a scan runs once after a
domain reload, and again whenever a scene is opened or an undo moves objects
around underneath the tool. Destroyed entries are dropped as they are met.

One gap remains by design: an instance created by some other means, a manual
duplicate of a painted prop for example, is not in the list until the next scan.
It is still found by physics if it has a collider.

## The stroke ceiling

**Max Per Stroke** caps how many instances one press-drag-release can create, at
500 by default. A wide brush at high density dragged across a scene can otherwise
spawn thousands of objects before you let go, and undoing that is not the same as
never having done it.

While a stroke is running the scene view hint shows the running count against the
ceiling. Hitting it stops the stroke and reports once in the console; release and
paint again to carry on. Setting it to `0` removes the ceiling entirely, and the
Brush options warn when you do.

## How Min Distance is enforced

Two checks run before anything is instantiated. `PlacementRegistry` remembers
every point the current stroke already filled, which is what stops a dense
scatter from stacking on itself and needs no colliders at all.
`PaintedInstanceLookup` then probes the scene for instances painted earlier, which
uses `Physics.OverlapSphere` and therefore only sees instances that have a
collider. Both are skipped entirely when Min Distance is `0`.

The probe is filtered to prefabs that are in the palette, the same rule the eraser
uses, so the surface you are painting on never counts as a neighbour.

## Where settings are stored

The palette and every placement option are saved in
`ProjectSettings/MiPrefabsPainter.asset`, so a team working on the same project
shares one brush setup.

Whether painting is armed, the current paint or erase mode and the parent object
are kept in session state instead. Arming the brush therefore never dirties a
version controlled file, and the editor never starts back up with a live brush
that eats your next click.

## Technical details

### Requirements

* Unity **6.3** (`6000.3`) or newer
* Editor-only: no runtime code and no package dependencies

### Known limitations

Mi Prefabs Painter version 1.1.0 includes the following known limitations:

* The mesh fallback only sees meshes with **Read/Write** enabled in their import
  settings. The scene mesh list is cached and mesh bounds are tested before any
  geometry is read, but it is still slower than painting on colliders.
* Instances created outside the tool, such as a manual duplicate of a painted
  prop, are invisible to the eraser radius and to Min Distance until the painted
  instance index next rescans, unless they carry a collider.

### Package contents

|Location|Description|
|---|---|
|`Editor/Configuration/`|Settings, palettes and the enums they are made of. The data model, and nothing that acts on it.|
|`Editor/Surfaces/`|Finding the surface under a ray: colliders first, then raw `MeshFilter` geometry, with the caches that makes affordable. Depends on nothing else in the package.|
|`Editor/Indexing/`|The spatial hash of painted instances and the lookups over it, which is how the eraser, Min Distance and foliage filling know what is already there.|
|`Editor/Placement/`|Turning a surface hit into an instance, and the four things a click can do to one: place, erase, replace, select.|
|`Editor/Sampling/`|Deciding which points a dab fills. The uniform scatter for additive painting and the world anchored lattice for foliage.|
|`Editor/Painting/`|The Scene view brush itself: the event hook, the gizmos and the ghost preview.|
|`Editor/UI/`|The dockable window and its views.|
|`Editor/Diagnostics/`|The session recorder that writes a debug report.|

## Document revision history

|Date|Reason|
|---|---|
|Jul 27, 2026|Document created. Matches package version 1.0.0.|
|Jul 28, 2026|Brushes, the Settings section and the foliage options added. Matches package version 1.1.0.|
