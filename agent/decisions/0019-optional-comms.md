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
