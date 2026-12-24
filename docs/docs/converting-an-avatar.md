---
sidebar_position: 3
---

# Converting an avatar

## 1. Import the avatar

Import the original prefab with its dependencies and place it in a scene. Add clothing and
accessories under the avatar root. Keep missing VRChat scripts in place so Watari can read
the saved component data. Save the scene before scanning scene-only components.

For a raw `.vrm` file, follow [the VRM import steps](what-converts/vrm.md). For controls,
check the [HVR package requirements](installation.md#project-requirements).

## 2. Open the window

**Tools > Watari > Convert Avatar to Basis**, or right-click the avatar in the hierarchy and pick
the same entry.

![Opening the window from the Tools menu](/img/convert-menu.webp)

The window scans the avatar as soon as one is selected. It reports what it detected, how many
components it found, and what a conversion would produce. Nothing has been written yet.

<div className="screenshot-tall">

![The window after scanning an avatar](/img/window-scanned.webp)

</div>

## 3. Read what it found

Compare the source counts with the proposed output. Expand **Diagnostics** for missing
references, skipped settings and approximations. For example, a box contact can appear in
the source count without creating a Basis receiver.

Look up each code in [Reading the report](reading-the-report.md).

## 4. Choose what to convert

Use **Targets** to select categories. **Advanced** adds colliders, tuning and individual
prefab and item choices. Check the selection before converting another avatar. Watari remembers
category settings between sessions.

See [Conversion options](conversion-options.md).

## 5. Convert

The **Convert** button shows the number of selected items. Watari applies the selection to the
scene in one undo step and reports the result.

Check the replacement prompt for existing components that match this selection.
For [contacts](what-converts/contacts.md#converting-again), this includes matching tags and
position. Undo restores scene changes, including unpacked clothing and removed UniVRM drivers.

[Baked motion clips](what-converts/authored-motion.md) are project assets and survive undo.

## 6. Check the result

Press **Test In Editor** on the `BasisAvatar` component. Jiggle physics and authored motion both
run only once an avatar is calibrated, so plain Play mode will not show anything moving.

Compare the hair, tail and skirt with how they behaved before. Stiffness and drag are fits
rather than conversions and can be adjusted under **Advanced**: see
[Physics](what-converts/physics.md).

## Adding clothing later

Convert new clothing on its own: select the clothing object rather than the avatar, and convert
that. A conversion only replaces components on the objects it is about to write to, so
everything already converted stays as it is, including any tuning you have done by hand.
