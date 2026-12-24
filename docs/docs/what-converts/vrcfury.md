---
sidebar_position: 8
---

# VRCFury

[VRCFury](https://vrcfury.com/) applies its components only when VRChat builds an avatar. On Basis
they do nothing, so Watari reads them from the original avatar and rebuilds what they describe.
VRCFury does not need to be installed.

## Bringing the avatar over

1. In the VRChat project, select the avatar prefab that still carries the VRCFury components.
   Assets > Export Assets, enable **Include dependencies**, Export.
2. In the Basis project, Assets > Import Package > Custom Package.
3. Select the avatar in the Watari window and convert.

Do not export a copy made with Build an Editor Test Copy. Its components are already applied
and removed, its menus are stored in binary form, and its controllers live under `Packages/`,
which the export leaves out. The report names such a copy as `source.builtCopy`.

## Toggle

A [Toggle](https://vrcfury.com/components/toggle/) has a menu item, a parameter and a list of
actions. With HVR Basis Comms, supported actions become a Vixxy control. A slider's network
bit width override is dropped (`vrcfury.slider.bitWidth`).

| Action | On Basis |
|---|---|
| Object Toggle | Object on or off in each state |
| BlendShape | Shape value on every skinned mesh that has it, or the one named |
| Material Property | Float, colour or vector on every renderer, or the one named |
| Scale | Multiplier applied to the instance's local scale on each axis |
| Animation Clip | [Supported constant values](menu-toggles.md#what-can-be-rebuilt) |
| Poiyomi flipbook frame and UV tile | Frame number or tile visibility on the named renderer |
| SCSS shader inventory | Inventory slot switched on and off |
| Material swap, FX float, SPS and other unsupported actions | Skipped (`vrcfury.action.dropped`) |

Clip paths resolve from the owner up to the avatar root. A leading slash starts at the
avatar root. A scale curve on the root multiplies the avatar's scale. Missing clips and
unsupported animation produce `vrcfury.clip.unresolved` and `vrcfury.clip.unsupported`.

Shader actions require a shader with the corresponding properties on Basis. The report
lists skipped actions restricted to a platform, local player or remote players under
`vrcfury.action.condition`.

- A slider toggle becomes a Vixxy slider. The saved flag and default carry over.
- The menu item keeps the last segment of the path and the enabled icon.
- A hold button, or a toggle with no menu item, is not rebuilt: `vrcfury.toggle.dropped`.
- Transitions, separate local states, the security lock and driven parameters are ignored:
  `vrcfury.toggle.animatorOnly`.
- Toggles sharing an exclusive tag do not turn each other off: `vrcfury.exclusiveTag`.

## Full Controller

A [Full Controller](https://vrcfury.com/components/full-controller/) merges a controller, menus
and parameters from assets. Read like the avatar's own menu and FX controller; see
[Menu toggles](menu-toggles.md). Only FX-type controllers are read.

## Armature Link

[Armature Link](https://vrcfury.com/components/armature-link/) parents clothing bones under the
avatar's bones. Select **Armature links** to apply this change on its own.
Leaving out the clothing prefab also excludes its links.

- Bones are matched by name from the link's target down, as VRCFury matches them.
- A matched bone is aligned to its avatar bone as the link asks and renamed
  `[VF] <bone> from <clothing>`.
- A bone with no match stays under its clothing parent.
- A link saved in the old Auto mode merges the whole tree when a mesh outside the link root is
  skinned to it, as VRCFury decides when it upgrades the link: `vrcfury.armatureLink.auto`.
- A bone inside a PhysBone chain stays with the chain: `vrcfury.armatureLink.physBone`.
- The clothing's prefab instance is unpacked first, because Unity does not allow a bone to
  leave one: `apply.unpacked`. Undo restores it. Converting the avatar again no longer reads that
  clothing.
- Bone count is not reduced. VRCFury also merges the clothing's skins onto the avatar's bones;
  that is not done here.

## Not read

Every other VRCFury feature is listed by name: `vrcfury.feature.unread`. The ones an avatar is
most likely to carry:

- **BlendShape Link**: shape values are not copied from the body to clothing meshes.
- **Gestures, Blink Controller, Advanced Visemes, When-Talking State, Smooth Loop Builder**:
  driven by the animator, which is not run.
- **Toes Puppet, Security Pin Number, Droppable, World Drop**: no Basis equivalent.
- **Anchor Override Fix, Bounding Box Fix, Fix Write Defaults, Blendshape Optimizer, Direct Tree
  Optimizer, Parameter Compressor**: act on VRChat's build only.
