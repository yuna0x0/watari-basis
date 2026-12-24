---
sidebar_position: 1
---

# Watari

Watari converts avatars, clothing and accessories in the Unity Editor for
[Basis](https://basisvr.org/). Select an avatar in the scene to preview what will change,
choose the components to convert and review any settings that need manual work.

## Start with the original avatar

[Install Watari](installation.md) in a compatible Basis project, then
[convert a scene instance](converting-an-avatar.md). Keep the source prefab and any missing
scripts until the scan is complete. Save the scene first if you added components there.

## What do you want to keep?

| Feature | Conversion guide |
| --- | --- |
| Hair, clothing and accessories | [Physics](what-converts/physics.md), [constraints](what-converts/constraints.md), [contacts](what-converts/contacts.md) |
| Eye height, speech and first-person visibility | [Avatar descriptor](what-converts/avatar-descriptor.md), [VRM](what-converts/vrm.md) |
| Outfits and expressions | [Menu controls](what-converts/menu-toggles.md), [Modular Avatar](what-converts/modular-avatar.md), [VRCFury](what-converts/vrcfury.md) |
| Rotation animation | [Authored motion](what-converts/authored-motion.md) |
| Humanoid tracking | [Rig check](what-converts/rig-check.md) |

## Before writing changes

Use [conversion options](conversion-options.md) to select a category, prefab or individual item.
Check [the report](reading-the-report.md) for dropped settings and approximations. For example,
a contact can detect touch even when the animator action it triggered cannot be rebuilt.

[Versions checked](versions.md) lists the tested packages. [Limitations](limitations.md) covers
what still needs work in the target project.
