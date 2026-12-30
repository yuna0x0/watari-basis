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
| [Modular Avatar](https://github.com/bdunderscore/modular-avatar/releases/tag/1.20.2) | 1.20.2 with [NDMF 1.15.4](https://github.com/bdunderscore/ndmf/releases/tag/1.15.4) |
| [VRCFury](https://github.com/VRCFury/VRCFury/releases/tag/com.vrcfury.vrcfury/1.1565.0) | 1.1565.0 |

## Target project

| Target | Checked against |
|---|---|
| Basis | [c0d7d83d1](https://github.com/BasisVR/Basis/commit/c0d7d83d1d14802700a4baab4c68f13ce29023e6), 2026-12-30 |
| Unity | 6000.7.1f1 |
| Jiggle Physics | 16.0.1 |
| HVR Basis Comms | [1.0.3](https://github.com/BasisVR/HVRBasisComms/tree/v1.0.3), [0.0.1](https://github.com/BasisVR/HVRBasisComms/tree/v0.0.1) |
| HVR Basis Freehand Menu | [1.0.3](https://github.com/BasisVR/HVRBasisFreehandMenu/tree/v1.0.3), [1.0.0](https://github.com/BasisVR/HVRBasisFreehandMenu/tree/v1.0.0) |
| HVR Basis NDMF Hook | [0.0.1](https://github.com/BasisVR/HVRBasisNDMF/tree/v0.0.1) |

Basis SDK 0.0.1 spans several revisions. Watari requires contacts and the first-person
renderer lists added in [2e935996e](https://github.com/BasisVR/Basis/commit/2e935996e4a92f7e3dcd9a4e4d55dea9a731124d).
Comms and Freehand Menu 1.0.3 require Basis from 2026-12-29 or later.

Watari 0.15.0 writes Vixxy controls with Comms 0.0.1 through 1.x. With other Comms
versions, Watari skips controls and switched motions (`vixxy.unsupportedVersion`).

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

Toggles, Full Controllers and Armature Links as 1.1565.0 writes them. A Full Controller's face
tracking settings are reported as `vrcfury.fullController.faceTracking`. Files written by an older
VRCFury are read the way VRCFury upgrades them. See [VRCFury](what-converts/vrcfury.md).
