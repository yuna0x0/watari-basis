# 0019: Optional HVR Basis Comms

**Status:** accepted, 2026-12-24. Supersedes the HVR part of 0010.

Basis moved Comms and the NDMF hook to separate packages. Keep the SDK and Jiggle Physics
as VPM dependencies. The editor and test assemblies use a named assembly reference and
`versionDefines` to compile the Vixxy writer and its direct consumers with Comms 0.x.
Unity 6000.7 compiles the same assemblies when that optional reference is absent.

A scan still describes controls without Comms. Exclude them and their switched motions from
writes and replacements. Standalone motions, contacts and avatar settings stay available.
Check for both the NDMF hook and Modular Avatar before reporting hierarchy work as delegated.

Comms 1.x needs a separate check of the layered property format and NDMF ownership.
Before enabling it, test material swaps and multiple writers, then compare the built avatar's
menu and reactive components with the editor hierarchy. Each action should have one owner.

## 2026-12-30 | Comms 1.x

Enable the writer for Comms 0.0.1 through 1.x. Keep the separate installation and fallback.
Comms 1.0.3 registers one Basis layer per activation or property. A discrete choice without
a binding gets opacity zero. A slider keeps both resolved endpoints opaque. An unbound axis
of a bound vector keeps its scanned value.

Comms gives priority to layers with a transparent choice. Within each group, earlier controls
in the hierarchy take precedence. The root hosts Watari's controls, so a component condition
there can override all of them.

The NDMF build removed Modular Avatar reactive components and retained one control and menu
item per converted action. The overlap test exercises both owners of one blendshape.
Material swaps and mesh regions have runtime coverage upstream and no Watari mapping.
