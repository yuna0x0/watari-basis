using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
using yuna0x0.Basis.Convert.Sources;
using yuna0x0.Basis.Convert.Model;

namespace yuna0x0.Basis.Convert.Pipeline
{
    /// <summary>A menu toggle Modular Avatar would install, and the prefab it came from.</summary>
    public sealed class ModularAvatarToggle
    {
        public ResolvedToggle Toggle;
        public Transform PathRoot;

        /// <summary>The prefab the toggle and everything it switches belong to.</summary>
        public ConversionSource Source;
    }

    /// <summary>
    /// <summary>
    /// Finds the toggles a piece of clothing installs through Modular Avatar.
    /// <para>
    /// Modular Avatar's hierarchy components work on Basis, but these two do not: a menu item
    /// targets VRChat's expression menu and a merged animator targets its animator layer slots,
    /// neither of which Basis has. Read together they describe a toggle completely, which is all
    /// a Vixxy control needs.
    /// </para>
    /// <para>
    /// A merged animator addresses objects relative to the object holding it, so its clip paths
    /// are rebased onto that object before anything is resolved.
    /// </para>
    /// </summary>
    public static class ModularAvatarToggleResolver
    {
        /// <summary>Paths in a merged animator's clips are relative to the component's object.</summary>
        private const int PathModeRelative = 0;

        public static List<ModularAvatarToggle> Resolve(
            List<UnityYamlDocument> documents, PrefabObjectResolver resolver,
            ConversionSource source, HierarchyLocator hierarchy = null,
            List<ConversionDiagnostic> diagnostics = null)
        {
            List<ModularAvatarToggle> resolved = new List<ModularAvatarToggle>();
            if (documents == null || resolver == null || source?.Root == null)
            {
                return resolved;
            }

            List<MergedAnimator> animators = ReadAnimators(documents, resolver, source);
            List<MaMenuItemData> items = ReadMenuItems(documents);

            // A merged animator is only needed by the toggles that have one. An Object Toggle
            // describes what it switches by itself, so requiring an animator here missed them.
            if (items.Count == 0)
            {
                return resolved;
            }

            // Entries are grouped by parameter for the same reason the avatar's own menu is:
            // several of them commonly share one and pick different values from it.
            Dictionary<string, List<MaMenuItemData>> byParameter =
                new Dictionary<string, List<MaMenuItemData>>();

            foreach (MaMenuItemData item in items)
            {
                if (!item.IsToggle)
                {
                    continue;
                }

                // Modular Avatar assigns a parameter to a toggle that names none, from the
                // object's name (ParameterAssignerPass, AUTOMATIC_PARAMETER_PREFIX).
                if (string.IsNullOrEmpty(item.Parameter)
                    && resolver.TryResolveTransform(item.OwnerGameObjectFileId, out Transform owner))
                {
                    item.Parameter = AutomaticParameterPrefix + owner.name;
                }

                if (string.IsNullOrEmpty(item.Parameter))
                {
                    continue;
                }

                if (!byParameter.TryGetValue(item.Parameter, out List<MaMenuItemData> shared))
                {
                    shared = new List<MaMenuItemData>();
                    byParameter[item.Parameter] = shared;
                }

                shared.Add(item);
            }

            hierarchy ??= new HierarchyLocator(source.Root, new List<ConversionSource> {source});
            ReadReactions(documents, resolver, source, hierarchy, byParameter, resolved, diagnostics);

            foreach (KeyValuePair<string, List<MaMenuItemData>> group in byParameter)
            {
                if (Already(resolved, group.Key))
                {
                    continue;
                }

                foreach (MergedAnimator animator in animators)
                {
                    List<FxToggleLayer> layers = FxControllerReader.FindToggleLayers(
                        animator.Controller, new[] {group.Key});

                    if (layers.Count == 0)
                    {
                        continue;
                    }

                    FxToggleLayer layer = layers[0];
                    ResolvedToggle toggle = new ResolvedToggle
                    {
                        MenuName = NameOf(group.Value, group.Key, resolver),
                        IconGuid = group.Value.Count == 1 ? group.Value[0].IconGuid : null,
                        IconFileId = group.Value.Count == 1 ? group.Value[0].IconFileId : 0,
                        Parameter = group.Key,
                        LayerName = layer.LayerName,
                    };

                    toggle.GuardedBy.AddRange(layer.GuardedBy);

                    foreach (FxParameterState state in layer.States)
                    {
                        MaMenuItemData item = group.Value.Find(m => Mathf.RoundToInt(m.Value) == state.Value);
                        toggle.Choices.Add(new ResolvedChoice
                        {
                            IconGuid = item?.IconGuid,
                            IconFileId = item?.IconFileId ?? 0,
                            Name = ChoiceName(group.Value, state.Value, layer),
                            Value = state.Value,
                            Effects = Rebase(ToggleResolver.EffectsOf(state), animator.Prefix),
                            Clip = state.Clip,
                        });
                    }

                    resolved.Add(new ModularAvatarToggle {Source = source, Toggle = toggle});
                    break;
                }
            }

            return resolved;
        }

        /// <summary>Modular Avatar's prefix for parameters it assigns at build time.</summary>
        public const string AutomaticParameterPrefix = "__MA/AutoParam/";

        /// <summary>
        private static Transform FindFrom(Transform root, string path)
        {
            if (root == null)
            {
                return null;
            }

            Transform found = root.Find(path);
            if (found != null)
            {
                return found;
            }

            string prefix = root.name + "/";
            return path.StartsWith(prefix) ? root.Find(path.Substring(prefix.Length)) : null;
        }
        private static bool Already(List<ModularAvatarToggle> resolved, string parameter)
        {
            foreach (ModularAvatarToggle toggle in resolved)
            {
                if (toggle.Toggle.Parameter == parameter)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ReadReactions(List<UnityYamlDocument> documents, PrefabObjectResolver resolver,
            ConversionSource source, HierarchyLocator hierarchy, Dictionary<string, List<MaMenuItemData>> byParameter,
            List<ModularAvatarToggle> resolved, List<ConversionDiagnostic> diagnostics)
        {
            Dictionary<MaMenuItemData, ResolvedToggle> controls = new Dictionary<MaMenuItemData, ResolvedToggle>();
            foreach (UnityYamlDocument document in documents)
            {
                bool shapes = IsKind(document, SourceComponentKind.MaShapeChanger);
                if (!shapes && !IsKind(document, SourceComponentKind.MaObjectToggle))
                {
                    continue;
                }

                MaObjectToggleData data = shapes ? ModularAvatarDocumentReader.ReadShapeChanger(document)
                    : ModularAvatarDocumentReader.ReadObjectToggle(document);
                MaMenuItemData item = MenuItemOn(byParameter, data.OwnerGameObjectFileId);
                if (item == null)
                {
                    continue;
                }

                if (!controls.TryGetValue(item, out ResolvedToggle toggle))
                {
                    toggle = new ResolvedToggle
                    {
                        MenuName = MenuNameOf(item, resolver),
                        IconGuid = item.IconGuid,
                        IconFileId = item.IconFileId,
                        Parameter = item.Parameter,
                        LayerName = "Modular Avatar",
                        Saved = item.IsSaved,
                        NetworkSynced = item.IsSynced,
                        DefaultValue = item.IsDefault ? 1 : 0,
                    };
                    toggle.Choices.Add(new ResolvedChoice {Name = "OFF", Value = 0});
                    toggle.Choices.Add(new ResolvedChoice {Name = "ON", Value = 1});
                    controls.Add(item, toggle);
                }

                ClipEffects acting = data.Inverted ? toggle.WhenOff : toggle.WhenOn;
                foreach (MaToggledObject switched in data.Objects)
                {
                    string path = PathOf(switched, resolver, source, hierarchy);
                    if (path == null)
                    {
                        diagnostics?.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                            "modularAvatar.targetMissing", $"'{toggle.MenuName}' has an unresolved object."));
                        continue;
                    }

                    (switched.Active ? acting.Activated : acting.Deactivated).Add(path);
                }

                foreach (MaShapeChange shape in data.Shapes)
                {
                    if (!shape.Set)
                    {
                        diagnostics?.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                            "modularAvatar.shapeDelete", $"'{toggle.MenuName}' cannot restore deleted mesh regions."));
                        continue;
                    }

                    string path = PathOf(shape.Target, resolver, source, hierarchy);
                    Transform target = path == null ? null : path == "" ? hierarchy.Root : hierarchy.Root.Find(path);
                    Mesh mesh = target == null ? null : target.GetComponent<SkinnedMeshRenderer>()?.sharedMesh;
                    if (mesh == null || string.IsNullOrEmpty(shape.ShapeName) || mesh.GetBlendShapeIndex(shape.ShapeName) < 0)
                    {
                        diagnostics?.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                            "modularAvatar.shapeMissing", $"'{toggle.MenuName}' cannot find blendshape '{shape.ShapeName}'."));
                        continue;
                    }

                    acting.BlendShapes.Add(new BlendShapeEffect
                    {
                        Path = path, ShapeName = shape.ShapeName, Value = shape.Value,
                    });
                }
            }

            foreach (var pair in byParameter)
            {
                List<MaMenuItemData> items = pair.Value;
                if (!items.Exists(controls.ContainsKey)) continue;
                ResolvedToggle toggle = items.Count == 1 ? controls[items[0]] : Selector(items, controls);
                if (toggle == null)
                {
                    diagnostics?.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped, "modularAvatar.sharedReaction",
                        $"'{pair.Key}' has conflicting or incomplete reactive choices."));
                    continue;
                }

                if (toggle.Choices.Exists(c => !c.Effects.IsEmpty))
                {
                    resolved.Add(new ModularAvatarToggle {Source = source, Toggle = toggle, PathRoot = hierarchy.Root});
                }
            }
        }

        // Each item contributes its active actions to one choice and its inverted actions to the others.
        private static ResolvedToggle Selector(List<MaMenuItemData> items,
            Dictionary<MaMenuItemData, ResolvedToggle> controls)
        {
            HashSet<int> used = new HashSet<int>();
            MaMenuItemData selected = null;
            foreach (MaMenuItemData item in items)
            {
                if (!controls.ContainsKey(item) || (item.IsDefault && selected != null)) return null;
                if (item.IsDefault) selected = item;
                if (!item.AutomaticValue && (item.Value < 0 || item.Value != Mathf.Round(item.Value)
                    || !used.Add((int)item.Value))) return null;
            }

            int next = 0;
            int Allocate()
            {
                while (!used.Add(next)) next++;
                return next++;
            }

            int initial = selected != null && !selected.AutomaticValue ? (int)selected.Value : Allocate();
            // Automatic choices use positive values even when a manual item is the default.
            next = Mathf.Max(1, next);
            var selector = new ResolvedToggle
            {
                MenuName = items[0].Parameter,
                Parameter = items[0].Parameter,
                LayerName = "Modular Avatar",
                DefaultValue = initial,
                Saved = items.Exists(m => m.IsSaved),
                NetworkSynced = items.Exists(m => m.IsSynced),
            };

            void AddChoice(MaMenuItemData active, int value)
            {
                var choice = new ResolvedChoice
                {
                    Name = active == null ? "OFF" : controls[active].MenuName,
                    IconGuid = active?.IconGuid,
                    IconFileId = active?.IconFileId ?? 0,
                    Value = value,
                };
                foreach (MaMenuItemData item in items)
                {
                    ClipEffects effects = item == active ? controls[item].WhenOn : controls[item].WhenOff;
                    choice.Effects.Activated.AddRange(effects.Activated);
                    choice.Effects.Deactivated.AddRange(effects.Deactivated);
                    choice.Effects.BlendShapes.AddRange(effects.BlendShapes);
                }
                selector.Choices.Add(choice);
            }

            if (selected == null) AddChoice(null, initial);
            foreach (MaMenuItemData item in items)
            {
                int value = !item.AutomaticValue ? (int)item.Value : item == selected ? initial : Allocate();
                AddChoice(item, value);
            }

            selector.Choices.Sort((a, b) => a.Value.CompareTo(b.Value));
            return selector;
        }

        /// <summary>Modular Avatar shows the label, else the object's name (ModularAvatarMenuItem).</summary>
        private static string MenuNameOf(MaMenuItemData item, PrefabObjectResolver resolver)
        {
            if (!string.IsNullOrEmpty(item.Label))
            {
                return item.Label;
            }

            if (resolver.TryResolveTransform(item.OwnerGameObjectFileId, out Transform owner))
            {
                return owner.name;
            }

            return string.IsNullOrEmpty(item.Name) ? item.Parameter : item.Name;
        }

        /// <summary>
        /// The path of a toggled object within this prefab. Modular Avatar prefers the object
        /// reference, then a path from the avatar root. Inside a prefab that path starts with the
        /// prefab's own root name when the outfit was authored under an avatar.
        /// </summary>
        private static string PathOf(MaToggledObject reference, PrefabObjectResolver resolver,
            ConversionSource source, HierarchyLocator hierarchy)
        {
            Transform root = hierarchy.Root;
            if (reference.TargetObjectFileId != 0L
                && resolver.TryResolveTransform(reference.TargetObjectFileId, out Transform asset)
                && hierarchy.TryLive(source, asset, out Transform live))
            {
                return PathWithin(root, live);
            }

            string path = reference.Path;
            if (string.IsNullOrEmpty(path)) return null;
            if (path == "$$$AVATAR_ROOT$$$") return "";
            if (root.Find(path) != null) return path;

            Transform local = hierarchy.LiveRootOf(source);
            if (local == null) return null;
            string prefix = source.Root.name + "/";
            if (path.StartsWith(prefix)) path = path.Substring(prefix.Length);
            Transform target = local.Find(path);
            return target == null ? null : PathWithin(root, target);
        }

        private static MaMenuItemData MenuItemOn(
            Dictionary<string, List<MaMenuItemData>> byParameter, long ownerFileId)
        {
            foreach (KeyValuePair<string, List<MaMenuItemData>> group in byParameter)
            {
                foreach (MaMenuItemData item in group.Value)
                {
                    if (item.OwnerGameObjectFileId == ownerFileId)
                    {
                        return item;
                    }
                }
            }

            return null;
        }

        private sealed class MergedAnimator
        {
            public AnimatorController Controller;

            /// <summary>Path of the object holding the component, within its own prefab.</summary>
            public string Prefix = string.Empty;
        }

        private static List<MergedAnimator> ReadAnimators(
            List<UnityYamlDocument> documents, PrefabObjectResolver resolver,
            ConversionSource source)
        {
            List<MergedAnimator> animators = new List<MergedAnimator>();

            foreach (UnityYamlDocument document in documents)
            {
                if (!IsKind(document, SourceComponentKind.MaMergeAnimator))
                {
                    continue;
                }

                MaMergeAnimatorData data =
                    ModularAvatarDocumentReader.ReadMergeAnimator(document);

                AnimatorController controller = ToggleResolver.LoadController(data.ControllerGuid);
                if (controller == null)
                {
                    continue;
                }

                // Relative paths are measured from the relative path root when one is set,
                // else from the component's own object (MergeAnimatorProcessor).
                string prefix = string.Empty;
                if (data.PathMode == PathModeRelative)
                {
                    Transform root = source.Root.transform;
                    Transform from = null;
                    if (data.RelativePathRootFileId != 0L)
                    {
                        resolver.TryResolveTransform(data.RelativePathRootFileId, out from);
                    }

                    if (from == null && !string.IsNullOrEmpty(data.RelativePathRootPath))
                    {
                        from = FindFrom(root, data.RelativePathRootPath);
                    }

                    if (from == null)
                    {
                        resolver.TryResolveTransform(data.OwnerGameObjectFileId, out from);
                    }

                    if (from != null && from.IsChildOf(root))
                    {
                        prefix = PathWithin(root, from);
                    }
                }

                animators.Add(new MergedAnimator { Controller = controller, Prefix = prefix });
            }

            return animators;
        }

        private static List<MaMenuItemData> ReadMenuItems(List<UnityYamlDocument> documents)
        {
            List<MaMenuItemData> items = new List<MaMenuItemData>();

            foreach (UnityYamlDocument document in documents)
            {
                if (IsKind(document, SourceComponentKind.MaMenuItem))
                {
                    items.Add(ModularAvatarDocumentReader.ReadMenuItem(document));
                }
            }

            return items;
        }

        /// <summary>
        /// A stripped document is excluded: it is a back reference to a component defined in a
        /// prefab this one is built from and holds none of its data, which is read from that
        /// file instead.
        /// </summary>
        private static bool IsKind(UnityYamlDocument document, SourceComponentKind kind)
        {
            return !document.Stripped
                && document.ClassId == UnityYamlScanner.ClassIdMonoBehaviour
                && document.TryGetScriptIdentity(out string guid, out long fileId)
                && KnownScriptIdentities.Resolve(guid, fileId) == kind;
        }

        /// <summary>
        /// A menu item with no label of its own is named after the object carrying it. Several
        /// items sharing a parameter name the choices instead, so the parameter names the
        /// control.
        /// </summary>
        private static string NameOf(
            List<MaMenuItemData> items, string parameter, PrefabObjectResolver resolver)
        {
            if (items.Count != 1)
            {
                return parameter;
            }

            MaMenuItemData item = items[0];
            if (!string.IsNullOrEmpty(item.Name))
            {
                return item.Name;
            }

            return resolver.TryResolveTransform(item.OwnerGameObjectFileId, out Transform host)
                ? host.name
                : parameter;
        }

        private static string ChoiceName(
            List<MaMenuItemData> items, int value, FxToggleLayer layer)
        {
            foreach (MaMenuItemData item in items)
            {
                if (Mathf.RoundToInt(item.Value) == value && !string.IsNullOrEmpty(item.Name))
                {
                    return item.Name;
                }
            }

            if (!layer.IsSelector)
            {
                return value == 0 ? "OFF" : "ON";
            }

            return $"{layer.Parameter} {value}";
        }

        internal static string PathWithin(Transform root, Transform target)
        {
            if (target == root)
            {
                return string.Empty;
            }

            string path = target.name;
            Transform walk = target.parent;

            while (walk != null && walk != root)
            {
                path = walk.name + "/" + path;
                walk = walk.parent;
            }

            return walk == root ? path : string.Empty;
        }

        /// <summary>
        /// Moves a clip's paths from the object the animator was merged onto into the prefab's
        /// own space, which is where everything else in this source is addressed from.
        /// </summary>
        internal static ClipEffects Rebase(ClipEffects effects, string prefix)
        {
            if (effects == null || string.IsNullOrEmpty(prefix))
            {
                return effects;
            }

            for (int i = 0; i < effects.Activated.Count; i++)
            {
                effects.Activated[i] = Join(prefix, effects.Activated[i]);
            }

            for (int i = 0; i < effects.Deactivated.Count; i++)
            {
                effects.Deactivated[i] = Join(prefix, effects.Deactivated[i]);
            }

            foreach (TransformEffect effect in effects.Transforms)
            {
                effect.Path = Join(prefix, effect.Path);
            }

            foreach (ComponentEnableEffect enable in effects.ComponentEnables)
            {
                enable.Path = Join(prefix, enable.Path);
            }

            for (int i = 0; i < effects.AnimatedRotationPaths.Count; i++)
            {
                effects.AnimatedRotationPaths[i] =
                    Join(prefix, effects.AnimatedRotationPaths[i]);
            }

            foreach (BlendShapeEffect shape in effects.BlendShapes)
            {
                shape.Path = Join(prefix, shape.Path);
            }

            foreach (MaterialPropertyEffect material in effects.MaterialProperties)
            {
                material.Path = Join(prefix, material.Path);
            }

            return effects;
        }

        internal static string Join(string prefix, string path)
        {
            return string.IsNullOrEmpty(path) ? prefix : prefix + "/" + path;
        }
    }
}
