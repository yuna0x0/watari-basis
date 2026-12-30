---
sidebar_position: 5
---

# Menu toggles

Watari builds an [HVR Vixxy](https://docs.hai-vr.dev/docs/basis/avatar-customization/vixxy)
control and menu item for each supported toggle. Each choice stores the values to set on the
avatar.

Install [HVR Basis Comms](../installation.md) before converting controls. Add `HVR.Networking`
to the avatar for control initialization. If the package is absent, the scan still lists the
controls. Switched motions stay with their controls, and independent motions remain available.

Watari converts shader properties. It skips material swaps and does not create mesh region
switches or HVR Component Conditions.

## How a toggle is found

Watari reads actions directly from [VRCFury toggles](vrcfury.md#toggle) and
[Modular Avatar reactive components](modular-avatar.md#rebuilt).

For a VRChat expression menu, Watari follows the parameter to its FX layer and reads the
values set by each state's clip.

A layer must have one controlling user parameter. A gesture layer that checks a toggle as a
secondary condition is skipped.

Basis does not drive VRChat parameters such as `IsLocal` and `InStation`. Watari rebuilds
the toggle without the guard and reports `vixxy.builtinGuard`.

Watari skips a layer if one parameter value can select two different states.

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

A disabled PhysBone or constraint is included only when a selected control can enable it.
Deselecting the only target of a control also excludes the control.

Script switches require a saved text clip with an identifiable script reference. Watari
matches the component on the original owner even when a constraint drives a different
transform. A missing or ambiguous component produces `vixxy.componentSwitch.dropped`.

## Overlapping controls

Watari reports `vixxy.overlap` when several controls set the same property. On Comms 1.x,
a toggle or selector choice that leaves a property unset is transparent for that property.
The next layer supplies the value. If no layer sets it, Basis restores the initial value.

Layers with a transparent choice take priority over fully opaque layers. Within each group,
the first control in hierarchy order wins. Controls on the same object use component order.
An HVR Component Condition on the avatar root can override converted controls.

Comms 0.x uses the last control applied. Missing values on 0.x, missing axes and slider
endpoints use the values on the scanned instance.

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
