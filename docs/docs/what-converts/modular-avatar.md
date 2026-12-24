---
sidebar_position: 7
---

# Modular Avatar

Watari reads [Modular Avatar](https://modular-avatar.nadena.dev/) components from saved
prefabs even when the package is absent. Keep the components on the original avatar.

## Build-time changes

**Merge Armature**, **Bone Proxy** and **Mesh Settings** run when the Basis build invokes
[NDMF](https://ndmf.nadena.dev/). Install Modular Avatar, NDMF and HVR Basis NDMF Hook
[before building](../installation.md). A missing integration produces
`modularAvatar.buildHookMissing`.

With the [tested hook](../versions.md), Modular Avatar applies initial reactive values at
build time. Watari writes menu changes to Vixxy for use after the build.

## Rebuilt

A **Menu Item** names the parameter and **Merge Animator** supplies the layer that uses it.
Watari traces the two together and writes a [Vixxy control](menu-toggles.md).

A Menu Item can drive **Object Toggle** and **Shape Changer** on the same object.
Watari combines the switches and **Set** weights in one control. An inverted component
acts while the item is off. The other state restores the values on the scanned avatar.

Items sharing a parameter in the same file can form a selector. Watari keeps integer
values and assigns unused values to automatic choices. Conflicting or incomplete sets
produce `modularAvatar.sharedReaction`.

Merged animator paths start at the merge target. For reactive targets, Watari checks the
object reference first, then the path from the avatar or clothing root.

## Other components

- **Shape Changer Delete** removes mesh regions. A weight cannot restore them
  (`modularAvatar.shapeDelete`).
- Menu-driven **Material Setter** and **Material Swap** actions require manual setup.
- **Reactive Move** requires animator-driven constraints (`modularAvatar.reactiveMove`).
- **Native Facial Tracking** targets the VRChat descriptor (`modularAvatar.nativeFT`).
- VRChat-specific build operations are reported under `modularAvatar.vrchatOnly`.

## Not covered

- Gimmick controllers whose layers are steered by several parameters at once, which are reported
  rather than guessed at.
- Menu structure. A rebuilt control keeps its label, not its place in a menu tree.
