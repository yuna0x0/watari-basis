---
sidebar_position: 2
---

# Installing

## Project requirements

Use a Basis content project or the `Basis` subfolder of a [framework checkout](https://github.com/BasisVR/Basis).
Open the project in the Unity editor named in `ProjectSettings/ProjectVersion.txt`.
Check the [tested revision](versions.md) for the contact and first-person renderer APIs.

The Basis SDK and Jiggle Physics are required. Add optional packages for the features you use.

| Feature | Additional setup |
| --- | --- |
| Vixxy controls and contact parameters | [HVR Basis Comms](https://github.com/BasisVR/HVRBasisComms) in the project and `HVR.Networking` on the avatar |
| Freehand menu | Comms and [HVR Basis Freehand Menu](https://github.com/BasisVR/HVRBasisFreehandMenu) |
| Modular Avatar hierarchy and mesh passes | Modular Avatar, NDMF, its Harmony dependency and [HVR Basis NDMF Hook](https://github.com/BasisVR/HVRBasisNDMF) |
| Importing a raw `.vrm` for editing | [UniVRM](what-converts/vrm.md) |

The [Basis Labs preset](https://github.com/BasisVR/basisvr.github.io/blob/main/packages/packagelists.json)
includes all three HVR packages. Modular Avatar and NDMF install separately.
Without Comms, Watari still scans controls and reports `vixxy.packageMissing`.

Comms 1.0.3 and Freehand Menu 1.0.3 require a Basis revision dated 2026-12-29 or later.
Use Watari 0.15.0 or later for controls and switched motions with Comms 1.x.

:::danger Do not install the VRChat SDK into a Basis project

It is not needed. VRChat components arrive as missing scripts, which is what Watari reads.

It changes layers and the physics collision matrix, which are project-wide. Basis uses layer 3
and layers 6 to 11 for its player, avatar and interaction handling, so this breaks Basis itself.

:::

## Choose an installation method

Use one method per project. [Git URL](#git-url) tracks development unless pinned.
The other methods below install published versions. Changes under **Unreleased** require
the development version.

## Basis Package Manager

[Basis Package Manager](https://github.com/BasisVR/BasisPackageManager) lists Watari in the
[Basis registry](https://basisvr.org/packages/). To create a new avatar project, run

```sh
basispm init-project MyAvatar --content
```

For an existing project, use its path in place of `MyAvatar`. Install Watari with

```sh
basispm --project MyAvatar install-package com.yuna0x0.basis.convert
```

For projects without the Basis Labs preset, install the HVR packages needed for each feature.

```sh
basispm --project MyAvatar install-package dev.hai-vr.basis.comms
basispm --project MyAvatar install-package dev.hai-vr.basis.freehand-menu
basispm --project MyAvatar install-package dev.hai-vr.basis.ndmf
```

## VPM

The package is published to a VPM listing at `https://vpm.yuna0x0.com/index.json`. Add that
listing to your VPM client once, and the package and its updates appear alongside everything else
you install that way.

### ALCOM

[ALCOM](https://vrc-get.anatawa12.com/en/alcom/) is an open-source VPM client with a graphical
interface, and works with any Unity project.

**Add the listing.** This is stored in ALCOM, not in a project.

1. Open **Resources** in the sidebar, on the **Repositories** tab, and press **Add Repository**.
2. Enter `https://vpm.yuna0x0.com/index.json` and confirm. It then sits in the list.

![Adding the listing as a repository in ALCOM](/img/install-alcom-repository.webp)

**Install it into your project.**

3. Open **Projects**. If your Basis project is not listed, press the arrow beside
   **Create New Project**, choose **Add Existing Project**, and pick the project folder.
4. Press **Manage** on its row.

![Adding an existing project and opening Manage](/img/install-alcom-project.webp)

5. Find **Watari (Converter for Basis)** and press the **+** at the end of its row.

![Installing Watari from the project's package list](/img/install-alcom-package.webp)

For a particular version, pick it from the **Installed** dropdown on that row instead of pressing
**+**. Updates later appear as a newer number under **Latest**.

### vrc-get

[vrc-get](https://github.com/vrc-get/vrc-get) is the command line client ALCOM is built on, so
the two share their repository list:

```sh
vrc-get repo add https://vpm.yuna0x0.com/index.json
vrc-get install com.yuna0x0.basis.convert
```

### VPM CLI

VRChat's own [VPM CLI](https://vcc.docs.vrchat.com/vpm/cli/) reads the same listing:

```sh
vpm add repo https://vpm.yuna0x0.com/index.json
vpm add package com.yuna0x0.basis.convert
```

## OpenUPM

For projects managed with plain Unity Package Manager rather than a VPM client.

With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html):

```sh
openupm add com.yuna0x0.basis.convert
```

Or add the scoped registry by hand, in **Edit > Project Settings > Package Manager**:

- Name: `OpenUPM`
- URL: `https://package.openupm.com`
- Scope: `com.yuna0x0.basis.convert`

Then add `com.yuna0x0.basis.convert` in **Window > Package Manager > + > Install package by
name**.

## Git URL

No extra tooling, and useful for trying an unreleased version.

**Window > Package Manager > + > Install package from git URL**:

```
https://github.com/yuna0x0/watari-basis.git?path=/Packages/com.yuna0x0.basis.convert
```

Add `#v{{VERSION}}` to the end to pin a version. Packages added this way are updated by removing and
re-adding them, or by changing the version at the end of the URL.

## Manual

Every release also has a `.unitypackage` attached, for projects that do not use a package manager
at all.

Download it from the
[releases page](https://github.com/yuna0x0/watari-basis/releases) and drag it into your project.
It restores to `Packages/com.yuna0x0.basis.convert`, so Unity treats it as an embedded package.
Updating means deleting that folder first, then importing the new one.
