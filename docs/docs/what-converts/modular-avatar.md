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

The [tested hook](../versions.md) invokes the NDMF pipeline. It does not translate menu-driven
reactive components to Vixxy. Watari handles the supported object toggles when HVR Basis Comms
is present.

## Rebuilt

A **Menu Item** names the parameter and **Merge Animator** supplies the layer that uses it.
Watari traces the two together and writes a [Vixxy control](menu-toggles.md).

`Object Toggle` needs no animator. Its objects switch while its own object is active, and the
menu item on that object drives it. Objects it does not name keep their authored state. An
inverted toggle acts while the item is off. An item with no parameter gets the one Modular Avatar
assigns from the object's name; default, saved and synced carry onto the control.

Paths inside a merged animator's clips are relative to the object the animator was merged at, and
are rebased before anything is resolved. An `Object Toggle` entry is resolved by its object
reference first, then by its path, which Modular Avatar records from the avatar root.

## Other components

- Menu-driven **Shape Changer**, **Material Setter** and **Material Swap** actions are reported
  under `modularAvatar.menus`.
- **Reactive Move** requires animator-driven constraints (`modularAvatar.reactiveMove`).
- **Native Facial Tracking** targets the VRChat descriptor (`modularAvatar.nativeFT`).
- VRChat-specific build operations are reported under `modularAvatar.vrchatOnly`.

## Not covered

- Gimmick controllers whose layers are steered by several parameters at once, which are reported
  rather than guessed at.
- Menu structure. A rebuilt control keeps its label, not its place in a menu tree.
