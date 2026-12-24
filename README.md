# Watari

Watari converts avatars, clothing and accessories in the Unity Editor for
[Basis](https://basisvr.org/). Select an avatar in the scene to preview what will change,
choose the components to convert and review any settings that need manual work.

[Installation](https://yuna0x0.github.io/watari-basis/docs/installation) |
[Conversion guide](https://yuna0x0.github.io/watari-basis/docs/converting-an-avatar) |
[Compatibility](https://yuna0x0.github.io/watari-basis/docs/versions)

## What converts

| Source | Basis output |
| --- | --- |
| PhysBones, VRM spring bones, Dynamic Bone | Jiggle Physics rigs and colliders |
| VRChat and VRM constraints | Basis constraints |
| VRChat contact senders and receivers | Sphere and capsule contacts |
| Avatar descriptor, head chop, VRM camera and expression data | Avatar settings, head chops, visibility, blink and visemes |
| VRCFury Armature Links | Clothing bones attached to the avatar |
| Supported rotation animation | Authored motion clips |
| Menu toggles, selectors, radial puppets and VRM expressions | Vixxy controls with HVR Basis Comms |
| VRCFury toggle actions and Modular Avatar menu reactions | Object and component switches, transforms, blendshapes and shader properties |

Watari checks humanoid rigs for Basis IK. The report lists approximations and skipped features,
including animator logic that cannot be represented by a control or a baked clip.

## Install in a Basis project

Use a [compatible Basis checkout](https://yuna0x0.github.io/watari-basis/docs/versions) and the
editor in its `ProjectSettings/ProjectVersion.txt`. HVR Basis Comms and the HVR NDMF Hook are
separate packages. Install them for Vixxy controls and Modular Avatar build passes respectively.

For the current development version, use this Git URL in Unity Package Manager.

```
https://github.com/yuna0x0/watari-basis.git?path=/Packages/com.yuna0x0.basis.convert
```

For a published version, see the [installation guide](https://yuna0x0.github.io/watari-basis/docs/installation)
for VPM, OpenUPM and manual installation.

## Convert an avatar

1. Import the original avatar and its clothing into a Basis project. Keep the VRChat SDK out
   of this project. Watari reads the saved data behind missing scripts.
2. Select the avatar root and open **Tools > Watari > Convert Avatar to Basis**.
3. Review **Diagnostics** and **Targets**, then press **Convert**.

Undo restores scene changes. Baked animation clips stay in the project.

## Contributing

Issues and pull requests are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) covers the development
setup, and [`agent/`](agent/README.md) holds the design notes and past decisions.

## License

MIT, see [LICENSE](LICENSE).

Basis, BasisVR and Basis Framework are trademarks of the Basis Project. This is an independent
tool, not affiliated with or endorsed by them.
