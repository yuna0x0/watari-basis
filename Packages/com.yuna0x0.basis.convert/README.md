# Watari

Watari converts avatars, clothing and accessories in the Unity Editor for
[Basis](https://basisvr.org/). Select an avatar in the scene to preview what will change,
choose the components to convert and review any settings that need manual work.

Install Watari from the [Basis registry](https://basisvr.org/packages/) with Basis Package Manager.
The Basis SDK and Jiggle Physics are required. Add HVR Basis Comms and place
`HVR.Networking` on the avatar for Vixxy controls.
Controls can switch objects, rigs and constraints, set blendshapes and material properties,
and change local position, rotation and scale. Modular Avatar build passes require Modular
Avatar, NDMF and HVR Basis NDMF Hook.

## Convert an avatar

1. Import the original avatar and its clothing into a Basis project. Keep the VRChat SDK out
   of this project. Watari reads the saved data behind missing scripts.
2. Select the avatar root and open **Tools > Watari > Convert Avatar to Basis**.
3. Review **Diagnostics** and **Targets**, then press **Convert**.

Undo restores scene changes. Baked animation clips stay in the project.

[Setup and supported versions](https://yuna0x0.github.io/watari-basis/docs/versions) |
[Reading the report](https://yuna0x0.github.io/watari-basis/docs/reading-the-report)

MIT licensed. Basis, BasisVR and Basis Framework are trademarks of the Basis Project.
Watari is independent of the Basis Project.
