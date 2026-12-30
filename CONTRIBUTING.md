# Contributing

## Setting up

Clone [BasisVR/Basis](https://github.com/BasisVR/Basis) and open its `Basis/` subfolder in the
editor listed in `ProjectSettings/ProjectVersion.txt`. Check the [tested revision](docs/docs/versions.md).
Watari references the Basis SDK and Jiggle Physics.

For the full suite, install the [optional packages](docs/docs/installation.md#project-requirements)
and both UniVRM formats. `WATARI_HAS_COMMS` enables the writer and integration tests from
Comms 0.0.1 up to 2.0.0 exclusive. `WATARI_LAYERED_COMMS` enables layered properties on 1.x.

With Modular Avatar, NDMF and the HVR Basis NDMF Hook installed, the suite builds a converted
avatar in memory. It checks attachment, first-person visibility, menu ownership and control
values after the build. Run the suite in a second project without those packages or Comms to check that
standalone motion still works and the report identifies missing build support.

Develop this repository separately and link the package into that project, so the two stay
independent:

```sh
ln -s /path/to/watari-basis/Packages/com.yuna0x0.basis.convert \
      /path/to/Basis/Basis/Packages/com.yuna0x0.basis.convert
```

Add that path to the Basis clone's `.git/info/exclude`, not its `.gitignore`, so nothing of
yours lands in a Basis commit. Work on a branch there and never commit to it.

## Tests

Run the EditMode tests from the Test Runner window, or headlessly with the
[Unity CLI](https://docs.unity.com/en-us/unity-cli):

```sh
unity test /path/to/Basis/Basis --mode EditMode --filter "yuna0x0.Basis.Convert*"
```

A passing run is not by itself proof that the code compiled. When a script in the package fails
to compile, the editor keeps the last assemblies that did, and the run reports those tests as
passing. Check the project's `Logs/Editor.log` for `error CS` before believing a pass, and delete
the results file first so a stale one cannot be read as a fresh one.

After a package reimport, check `Tests/Editor/Fixtures/BinaryPrefab.prefab` if the binary
asset tests fail. Unity can rewrite it as YAML. Restore the original binary fixture before
rerunning the suite.

After a Basis sync or a source package upgrade passes the suite, update `docs/docs/versions.md`:
the upstream commit id and date for Basis, the version for a source package, and
`ProductInfo.CheckedAgainst`.

Most of the code is deliberately free of scene and AssetDatabase access so it can be tested
without an editor open. Keep it that way: readers take text, mappers take plain data, and only
the writers touch Unity objects.

Fixtures live in `Tests/Editor/Fixtures`:

- `SampleAvatar`: a prefab with a descriptor, head chop, PhysBone, constraint, raycast and
  per-platform override as missing scripts, plus a menu, parameters, an animator and clips. The
  menu and animator cover a plain toggle, a shared-parameter selector, a radial puppet, a toggle
  guarded by a VRChat parameter, a toggle whose clip animates over time, and an unsteered layer.
- `SampleContacts`: contact filters, a rotated capsule, a proximity receiver and a box.
- `SampleClothing`: the Modular Avatar half.
- `SampleVrmAvatar`: one avatar per VRM format, each with a humanoid rig, a face with the
  blendshapes its expressions bind to, expressions, licence, eye offset and spring bones. The
  `Avatar` and mesh assets are generated.

Prefer extending these over a real avatar, so the suite runs without purchased assets. Tests that
read a real avatar find it through `LocalFixtures`, under each folder of `Assets/_UserContent`
and `Assets`, and skip when it is absent.

The animator half and the VRM rig and face are generated through
`Tools/Watari/Development/Regenerate Test Fixtures`; a hand-written state machine does not load.
The generated assets are committed; tests do not run the generator.

A conversion writes one asset, the baked motion clip, beside the animation it came from. A test
that applies a plan must redirect that: set `OutputFolder` on each planned motion to a folder
under `Assets` and delete it in teardown, or the run leaves files in the package.

Some tests need a real VRChat avatar imported into the Basis project. Those assets cannot be
distributed, so the tests skip themselves when the fixture is absent rather than failing. If you
are working on the readers, point the fixture path at an avatar you own.

## Style

Match the surrounding code, which follows the Basis codebase: four space indent, Allman braces,
PascalCase public members, `_camelCase` private fields, plain public fields over properties.
Log through `BasisDebug` with a tag rather than `Debug.Log`.

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/), as Basis
does. Describe what changed; skip tool or process detail.

## Things worth knowing before you change something

- **Everything this package ships is editor-only.** Basis validates avatars against an
  allow-list of component types at load, and ours are not on it. Persistent state belongs on a
  GameObject tagged `EditorOnly`, which the Basis build pipeline strips.
- **Conversion is destructive and undoable, on purpose.** Some of the mapping is a judgement
  call, so the output has to be editable and has to survive rebuilds. See
  `agent/decisions/0003`. The one exception is the baked motion clip, which is a project asset
  and stays after an undo; see `agent/decisions/0013`.
- **Anything the converter cannot carry over must produce a diagnostic**, not a silent omission.
- Do not commit third party assets: no VRChat SDK, no purchased avatars or plugins, in any form.
  Script GUIDs and field names are facts about a file format and are fine to record.

## Reporting a conversion that came out wrong

Include the source component's settings, what the converted result looked like, and what you
expected. If the source avatar is not yours to share, the settings alone are usually enough.

## Releasing

Releases are immutable: publishing locks the assets and the tag for good. The workflow attaches
everything to a draft and publishes it as a separate step. Keep that shape for prereleases too.

## Prose

`python3 scripts/check-prose.py` fails on a docs paragraph over 70 words or a changelog entry over
two lines. It runs in the Checks workflow; run it before a release.

## Documentation

The documentation site is a Docusaurus project in `docs/`, run with pnpm:

```sh
cd docs
pnpm install
pnpm start
```

Run `pnpm build` to check links and generate the production site. The
[screenshot list](docs/static/img/PLACEHOLDERS.md) covers missing images and
[the site guide](docs/README.md) covers adding a language.
