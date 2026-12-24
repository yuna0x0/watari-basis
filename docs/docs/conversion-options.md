---
sidebar_position: 4
---

# Conversion options

The scan covers the selected object and its children. Use **Targets** to choose what Watari
writes to the scene.

## Basic

| Option | What it writes |
|---|---|
| Physics | Jiggle physics rigs, from PhysBones, VRM spring bones and Dynamic Bone |
| Contacts | [Sphere and capsule senders and receivers](what-converts/contacts.md) |
| Constraints | Basis constraints, from VRChat and VRM constraints |
| Avatar descriptor | The `BasisAvatar` component: view position, visemes, blink and VRM visibility. Head chops go with it |
| Menu toggles | HVR Vixxy controls and their menu items, from menu toggles and VRM expressions |
| Authored motion | `BasisAuthoredMotion`, with a clip baked from each always-on animator layer |
| Armature links | Clothing bones moved under the avatar's, from VRCFury Armature Links. No component; the hierarchy changes |

Rows are disabled when no matching items are available. Menu toggles also need compatible
HVR Basis Comms. Switched motions require their control. Independent motions only require
**Authored motion**.

[Baked clips](what-converts/authored-motion.md) remain in the project after undo.

## Advanced

- **Colliders**, under Physics. Rigs are still written without them, and their bones pass through
  the body instead of resting on it.
- **A checkbox per prefab**, so an accessory parented onto an avatar can be left out. Prefabs
  that hold nothing convertible are summarised rather than listed.
- **A checkbox per rig, contact, constraint, toggle and motion**, each with what it affects.
- **The tuning weights** described in [Physics](what-converts/physics.md).

## How selection affects the report

The scan counts stay the same. **Selected** reflects the items Watari can write. Unavailable
controls and their switched motions do not count as manual exclusions.

Watari remembers categories between sessions. Rescanning resets individual selections.
