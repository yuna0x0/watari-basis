---
sidebar_position: 7
---

# Limitations

## Features that need manual work

- **Contacts.** Boxes, local-only contacts and unrepresentable filters are skipped. Receiver
  values do not reproduce animator logic. See [Contacts](what-converts/contacts.md).
- **Menu controls.** Vixxy output requires compatible HVR Basis Comms. See
  [Menu toggles](what-converts/menu-toggles.md).
- **VRChat raycasts.** Watari does not recreate hit-driven animator parameters.
- **VRM gaze.** Eye position, range and explicit renderer visibility carry over. Basis drives
  the eye bones. See [VRM](what-converts/vrm.md).
- **A VRM's metadata.** Its title, author and permissions are shown before you convert, and
  Basis has nowhere to keep them.
- **Two-axis and four-axis puppets.**
- **Animation that moves or scales something over time.** Only rotation is baked, so a toggle
  or layer that animates other properties over time is reported
  (`vixxy.notSimple`, `motion.notRotation`). See [Authored motion](what-converts/authored-motion.md).
- **Expression parameters as a system.** Vixxy controls hold their own state, so there is no
  parameter list to recreate.
- **Custom animation layers**, gestures, sitting and IK poses.
- **Anything that only exists while an animator runs.** Gesture blends, radials that scrub a
  clip through motion time, layers that interact. The animator is read to find the constant
  values a menu entry sets, never run. Such layers are named in the report (`fx.layersUnread`,
  `motion.motionTime`).
- **Unsaved changes to missing scripts.** Watari reads supported overrides from the saved
  scene, nested prefabs and variants. Save the scene before scanning.

## Converted with a caveat

- **Two physics settings are fits**, not conversions. See [Physics](what-converts/physics.md).
- **Wide angle limits are dropped** rather than clamped to something tighter.
- **A head chop applies in VR and on desktop alike**, whichever VRChat limited it to.
- **A wearer can override the eye limit.** Watari writes the avatar's eye look range from the
  source. Basis's **Override Eye Look Range** setting replaces it on the wearer's own view.
- **Face tracking can reset a toggle's blendshapes.** Basis adds face tracking to an avatar whose
  blendshapes have ARKit or Unified Expressions names. When tracking stops, every matched shape
  goes to 0, including one a converted toggle set, until the toggle changes again.
- **Idle Expressions add to smile, joy, surprise and sad shapes**, which a converted VRM
  expression selector may also set. The setting is on by default.
- **Global PhysBone colliders stay local.** Basis makes hands, arms and feet global on its own.
- **Shader properties affect every matching material slot** on the renderer. Comms 1.x uses
  renderer-specific material instances. Comms 0.x uses a material property block.
- **Modular Avatar merged animators** require one user parameter per toggle layer.
  [Object Toggle and Shape Changer Set](what-converts/modular-avatar.md#rebuilt) can use a
  Menu Item directly.
- **A toggle that waited on a VRChat parameter no longer waits.** `IsLocal`, `InStation`,
  `Seated` and the rest have no Basis equivalent, so a control guarded by one switches whenever
  it is used. The report names the guard that was dropped.
- **Authored motion carries rotation only.** A baked Basis motion clip holds nothing else, so a
  clip that also moves or scales something keeps the turning and reports the rest.
- **A baked motion clip is a project asset**, so an undo removes the components a conversion
  wrote but leaves the clip on disk.
- **A radial puppet becomes a slider between the two ends of its blend tree.** Vixxy interpolates
  in a straight line between choices, so motions the tree held in between are approximated by
  that line.
- **A VRM fills five of the fifteen visemes.** It names the vowels and no consonants, so the
  mouth moves on `aa`, `E`, `ih`, `oh` and `ou` and holds still on the rest.
- **None of the three VRM constraints is exact.** VRM's rotation constraint copies a delta from
  the source's rest pose, VRM's aim states no up direction, and nothing in Basis copies rotation
  about a single axis the way a roll constraint does. See [VRM](what-converts/vrm.md).

## Where the data comes from

Component data is read from prefab files, because in a Basis project the VRChat components are
missing scripts and only a file still holds their values. What was added in the scene rather
than in a prefab is read from the saved scene file. Things that follow:

- **The scene has to be saved.** Components added in the scene are read from its file, so an
  unsaved scene reports `scene.unsaved` and a scene with unsaved changes `scene.dirty`. An
  avatar placed from its FBX with everything added on the instance reads this way.
- **Unpacking a prefab in the Basis project drops its data.** A component whose script is
  missing keeps its values only while it comes from a file. Convert the linked instance instead
  of unpacking it. A scene saved where the scripts existed keeps everything added in it.
- **A file has to be text.** A binary prefab is `source.notText` and a binary scene
  `scene.notText`. Unity will not save a prefab whose scripts are missing, so a prefab's switch
  to Force Text happens in the project where the scripts are installed.
- **A prefab variant is read from every prefab above it as well**, since its own file holds
  only its overrides. The report names the base as `source.prefabVariant`.
- **A prefab nested inside another is read from its own file**, with the outer prefab's
  overrides applied to it first, including references that point back into the outer prefab. An
  avatar that keeps its armature clean and puts every component on a prefab of its own reads
  the same as one that does not.
- **PhysBones and colliders can refer across the prefab and scene boundary.** A saved
  scene can assign its own collider to a prefab PhysBone or use a prefab collider on a
  scene PhysBone. Missing references produce `physics.collider.unresolved`.

A copy built by VRCFury cannot be read. Convert the original avatar: see
[VRCFury](what-converts/vrcfury.md).

An imported `.vrm` is the exception. It is binary rather than text, and UniVRM has to be
installed for it to import at all, so its components are read directly. See
[VRM](what-converts/vrm.md).

## Things a conversion does not touch

Materials and shaders, meshes, the avatar's animator, and anything Basis fills in itself when the
`BasisAvatar` inspector is first opened.

### Shaders

Basis renders with URP. A material whose shader does not run there is swapped at load for
`Universal Render Pipeline/Lit`, keeping its base texture, colour, normal, metallic and occlusion
maps. What an avatar's materials need depends on the shader:

- **lilToon** regenerates its shaders for the project's pipeline on import. No material change.
- **Silent Cel Shading** has a URP pass in the same shader file. No material change.
- **MToon** for VRM 1.0 is chosen for URP by UniVRM when the `.vrm` is imported. VRM 0.x MToon
  has no URP shader and imports as unlit.
- **Poiyomi** 10.0.20 and later ships its URP shaders as a separate package, `Poi.Toon.URP`,
  for Unity 6. They are separate shaders, so each material has to be switched to the URP one.
  A Poiyomi material whose shader is missing offers **Switch to latest Toon** in its inspector,
  which picks the URP shader in a URP project. A locked material has to be unlocked first.

Basis keeps its own list of shaders known to work at
[docs.basisvr.org](https://docs.basisvr.org/en/docs/avatar/shaders).

### OSC

Basis listens for OSC on port 9000 and routes `/avatar/parameters/<name>` to the Vixxy control
whose address is `<name>`, on an avatar carrying HVR Basis Comms's Automatic Face Tracking or
OSC Acquisition component. A converted control's address is its parameter name, so an app that
drove the parameter on VRChat drives the control here.

Basis adds Automatic Face Tracking itself to an avatar with matching face blendshapes or humanoid
eye bones, unless the wearer turns off **Auto-Detect Face Tracking** and **Auto-Detect Eye
Tracking**.

Vixxy accepts a float as the first OSC argument. Boolean and integer values do not drive
controls. Comms 1.0.3 lists external control addresses in OSCQuery while the avatar receives OSC.
