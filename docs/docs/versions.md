---
sidebar_position: 9
---

# Versions checked

Watari reads the saved formats below. An unfamiliar script can produce
`source.unknownScript`. A new field on a known component may go undetected.

| Source | Checked against |
|---|---|
| [VRChat SDK](https://creators.vrchat.com/releases/release-3-10-7/) | 3.10.7 |
| [UniVRM](https://github.com/vrm-c/UniVRM/releases/tag/v0.131.5) | 0.131.5 |
| [Dynamic Bone](https://assetstore.unity.com/packages/tools/animation/dynamic-bone-16743) | 1.3.4 |
| [Modular Avatar](https://github.com/bdunderscore/modular-avatar/releases/tag/1.20.1) | 1.20.1 with [NDMF 1.15.4](https://github.com/bdunderscore/ndmf/releases/tag/1.15.4) |
| [VRCFury](https://github.com/VRCFury/VRCFury/releases/tag/com.vrcfury.vrcfury/1.1564.0) | 1.1564.0 |

## Target project

| Target | Checked against |
|---|---|
| Basis | [881ebff4e](https://github.com/BasisVR/Basis/commit/881ebff4e6ddb95edae52f385614495bc68060a5), 2026-12-22 |
| Unity | 6000.7.0f1 as pinned by Basis, 6000.7.1f1 with a URP compatibility change |
| Jiggle Physics | 16.0.1 |
| [HVR Basis Comms](https://github.com/BasisVR/HVRBasisComms) | 0.0.1 |
| [HVR Basis Freehand Menu](https://github.com/BasisVR/HVRBasisFreehandMenu) | 1.0.0 |
| [HVR Basis NDMF Hook](https://github.com/BasisVR/HVRBasisNDMF) | 0.0.1 |

Use **6000.7.0f1** with the listed Basis revision. Unity 6000.7.1f1 changed access to
rendering APIs. The embedded Universal Render Pipeline in that revision fails to compile
without corresponding updates to the runtime and editor assemblies.

The Basis SDK keeps the same version across different revisions. Check the commit for contact
and first-person support. HVR packages install separately. The Vixxy writer targets Comms 0.x.
With Comms 1.x or later it skips controls and switched motions (`vixxy.unsupportedVersion`).

See [project requirements](installation.md#project-requirements) for the packages each feature needs.

## VRChat SDK

Avatar components and what becomes of each on Basis. The SDK release that added a component is
given where the release notes state it.

| Component | On Basis |
|---|---|
| Avatar descriptor | Converts to a Basis Avatar. See [Avatar descriptor](what-converts/avatar-descriptor.md) |
| PhysBones and colliders | Convert to jiggle physics. See [Physics](what-converts/physics.md) |
| Expression menu and parameters | Toggles, selectors and radials are rebuilt as Vixxy controls. See [Menu toggles](what-converts/menu-toggles.md) |
| Contacts | [Spheres and capsules](what-converts/contacts.md) convert. Boxes (3.10.4) are reported as `contact.shape` |
| VRC Head Chop | Converts to a Basis Head Chop |
| Constraints, all six types (3.7.0) | Convert to Basis constraints. Smoothing (3.10.6) is reported as `constraint.smoothing.dropped` |
| Face Tracking on the descriptor (3.10.6) | Reported as `descriptor.faceTracking`; face tracking visemes, eyelids and gaze are reported on their own |
| Per-platform overrides (3.8.1) and impostor settings | Reported as `vrchat.buildSettings` |
| VRC Raycast (3.10.3) | Reported as `raycast.dropped` |
| Global PhysBone colliders (3.10.4) | Reported as `collider.global.dropped` |

## VRM

Checked against the specification text for VRMC_vrm 1.0 (expressions, lookAt, firstPerson, meta)
and VRMC_springBone 1.0, and against the consortium's sample models: Seed-san, the constraint and
twist sample, the two isBinary conformance models, the MToon UV animation test, and Alicia 0.51.
All six read and plan without an unrecognised component.

## Modular Avatar

Reactive Move and Native Facial Tracking are recognised and reported. See [Modular Avatar](what-converts/modular-avatar.md)
for which are rebuilt, which are left to Modular Avatar and which are reported.

## VRCFury

Toggles, Full Controllers and Armature Links as 1.1564.0 writes them. A Full Controller's face
tracking settings are reported as `vrcfury.fullController.faceTracking`. Files written by an older
VRCFury are read the way VRCFury upgrades them. See [VRCFury](what-converts/vrcfury.md).
