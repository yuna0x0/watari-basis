---
sidebar_position: 5
---

# Menu toggles

Watari traces a menu parameter through its animator layer and builds an
[HVR Vixxy](https://docs.hai-vr.dev/docs/basis/avatar-customization/vixxy) control with a menu
item. Each choice stores the values to set on the avatar.

Install [HVR Basis Comms](../installation.md) before converting controls. Add `HVR.Networking`
to the avatar for control initialization. If the package is absent, the scan still lists the
controls. Switched motions stay with their controls, and independent motions remain available.

The [tested version](../versions.md) supports material properties. Material swaps, layered
opacity, component conditions and mesh region switches are outside this conversion path.

## How a toggle is found

The expression menu names a parameter. The FX controller has a layer steered by that parameter,
with a clip on each side. Both are read, and the two clips are reduced to what they actually do.

A layer counts only when a single parameter of the avatar's own steers it, which keeps gesture
layers that mention a toggle as a secondary condition from being read as that toggle's own.

VRChat's own parameters, `IsLocal`, `InStation` and the rest, are not driven by Basis. A layer
guarded by one is still rebuilt, and the guard it no longer waits for is reported:
`vixxy.builtinGuard`. A layer with a state per gesture belongs to the gesture, not to the menu.

A layer where one value of the parameter leads to two different states is left alone as well.
Something other than the parameter is choosing between them, and reading it would keep whichever
transition happened to come first.

## What can be rebuilt

| Source | Vixxy output |
| --- | --- |
| Object activity | An activation on the object's Transform |
| PhysBone or VRChat constraint enabled state | An activation on the converted rig or Basis constraint |
| Unity component enabled state | Mesh, Skinned Mesh, Trail or Particle System Renderer, Box, Capsule, Mesh or Sphere Collider, or Cloth |
| Constant local position, rotation or scale | A vector or quaternion property on the target transform |
| Blendshape | A weight for each choice |
| Shader property | A float, colour or vector, including individual channels |
| Available menu and choice icons | Texture references on the menu item and choices |

A missing value or axis keeps the value on the scanned instance. A disabled PhysBone or
constraint is included only when a selected control can enable it. Deselecting the only
target of a control also excludes the control.

Script switches require a saved text clip with an identifiable script reference. Watari
matches the component on the original owner even when a constraint drives a different
transform. A missing or ambiguous component produces `vixxy.componentSwitch.dropped`.

## Controls with more than two states

An expression menu commonly puts several entries on one parameter, each setting a different
value, so that picking one clears the rest. Those entries are grouped by their parameter and
become one Vixxy control with a choice per value, named after the menu entry that selects it.

## Radial puppets

A radial drives a float rather than switching between states: its menu entry names its parameter
under `subParameters`, and its layer holds a blend tree rather than transitions. It becomes a
Vixxy control presented as a slider, with the lowest and highest motions in the tree as its two
choices.

Vixxy interpolates between the two ends. Rotations use spherical interpolation. A tree with
intermediate motions produces `vixxy.puppetEnds`.

Each control's Vixxy address is the toggle's parameter name. Basis routes an OSC float sent to
`/avatar/parameters/<name>` to that address; see [Limitations](../limitations.md#osc).

## What cannot

- Anything that animates over time other than rotation. Vixxy holds a value per choice, not a
  curve. A toggle whose clip turns transforms is converted: the animation becomes
  [authored motion](authored-motion.md) that the control switches on.
- Two-axis and four-axis puppets.
- Expression parameters as a system. Vixxy controls hold their own state, so there is no
  parameter list to recreate, and anything driven by parameters outside a toggle has to be
  rebuilt by hand.

A missing object produces `vixxy.targetMissing`. The control keeps its remaining targets.
