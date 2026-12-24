using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
using yuna0x0.Basis.Convert.Model;
using yuna0x0.Basis.Convert.Sources;

namespace yuna0x0.Basis.Convert.Pipeline
{
    public sealed class VrcFuryToggle
    {
        public ResolvedToggle Toggle;

        /// <summary>The prefab the component was read from.</summary>
        public ConversionSource Source;

        /// <summary>The scanned root after each binding has been resolved from its owner.</summary>
        public Transform PathRoot;
    }

    /// <summary>An Armature Link as read, with the prefab it sits in, for the planner.</summary>
    public sealed class VrcFuryArmatureLinkSource
    {
        public VrcFuryArmatureLinkData Data;
        public long OwnerGameObjectFileId;
        public ConversionSource Source;
        public PrefabObjectResolver Resolver;
    }

    /// <summary>What a pass over one prefab's VRCFury components found, for the report.</summary>
    public sealed class VrcFuryReadResult
    {
        public int Components;
        public int Toggles;
        public int FullControllers;
        public int ArmatureLinks;

        /// <summary>Other feature classes and how many of each, none of them read.</summary>
        public Dictionary<string, int> OtherFeatures = new Dictionary<string, int>();

        /// <summary>Action classes a toggle used that nothing here can express, with counts.</summary>
        public Dictionary<string, int> DroppedActions = new Dictionary<string, int>();

        public List<VrcFuryToggle> Resolved = new List<VrcFuryToggle>();
        public List<VrcFuryArmatureLinkSource> ArmatureLinkData = new List<VrcFuryArmatureLinkSource>();
        public List<ConversionDiagnostic> Diagnostics = new List<ConversionDiagnostic>();
    }

    /// <summary>
    /// Resolves Toggle actions and Full Controller bindings on the scanned avatar.
    /// Armature Link data is passed to the hierarchy planner.
    /// </summary>
    public static class VrcFuryToggleResolver
    {
        public static VrcFuryReadResult Resolve(
            List<UnityYamlDocument> documents, PrefabObjectResolver resolver, ConversionSource source,
            HierarchyLocator hierarchy = null)
        {
            VrcFuryReadResult result = new VrcFuryReadResult();
            if (documents == null || resolver == null || source?.Root == null)
            {
                return result;
            }

            // An action names objects anywhere on the avatar, VRCFury resolving them against
            // the avatar object rather than the prefab holding the component. Without a
            // hierarchy to locate them in, the prefab stands for the avatar.
            hierarchy ??= new HierarchyLocator(source.Root, new List<ConversionSource> { source });

            foreach (UnityYamlDocument document in documents)
            {
                if (document.Stripped
                    || document.ClassId != UnityYamlScanner.ClassIdMonoBehaviour
                    || !document.TryGetScriptIdentity(out string guid, out long scriptFileId)
                    || KnownScriptIdentities.Resolve(guid, scriptFileId) != SourceComponentKind.VrcFuryComponent)
                {
                    continue;
                }

                result.Components++;
                VrcFuryComponentData data = VrcFuryDocumentReader.Read(document);

                foreach (VrcFuryFeatureData feature in data.Features)
                {
                    switch (feature)
                    {
                        case VrcFuryToggleData toggle:
                            result.Toggles++;
                            ResolveToggle(toggle, data.OwnerGameObjectFileId, hierarchy, resolver, source, result);
                            break;

                        case VrcFuryFullControllerData controller:
                            result.FullControllers++;
                            ResolveFullController(controller, data.OwnerGameObjectFileId, hierarchy, resolver, source, result);
                            break;

                        case VrcFuryArmatureLinkData link:
                            result.ArmatureLinks++;
                            result.ArmatureLinkData.Add(new VrcFuryArmatureLinkSource
                            {
                                Data = link, OwnerGameObjectFileId = data.OwnerGameObjectFileId,
                                Source = source, Resolver = resolver,
                            });
                            break;

                        default:
                            Count(result.OtherFeatures, feature.Class);
                            break;
                    }
                }
            }

            return result;
        }

        private static void ResolveToggle(
            VrcFuryToggleData data, long ownerFileId, HierarchyLocator hierarchy,
            PrefabObjectResolver resolver, ConversionSource source, VrcFuryReadResult result)
        {
            string menuName = MenuNameOf(data.Name);
            Transform root = hierarchy.Root;

            if (string.IsNullOrEmpty(data.Name))
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.toggle.dropped",
                    $"A VRCFury toggle driven by the parameter '{data.GlobalParam}' has no menu "
                    + "item; something in the animator drives it. Not rebuilt."));
                return;
            }

            if (data.HoldButton)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.toggle.dropped",
                    $"'{menuName}' is a hold button, which acts only while held. Buttons are not "
                    + "rebuilt."));
                return;
            }

            ResolvedToggle toggle = new ResolvedToggle
            {
                MenuName = menuName,
                Parameter = data.UseGlobalParam && !string.IsNullOrEmpty(data.GlobalParam)
                    ? data.GlobalParam
                    : $"VF/{data.Name}#{ownerFileId}",
                LayerName = "VRCFury Toggle",
                IconGuid = data.Icon?.Guid,
                IconFileId = data.Icon?.FileId ?? 0,
                Saved = data.Saved,
                NetworkSynced = true,
                IsSlider = data.Slider,
                DefaultValue = data.Slider ? data.DefaultSliderValue : (data.DefaultOn ? 1f : 0f),
            };

            if (data.Slider && data.SliderBitWidthOverride != 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.slider.bitWidth",
                    $"'{menuName}' uses Vixxy networking. Its slider bit width override was dropped."));
            }

            ClipEffects on = new ClipEffects();
            ClipEffects off = new ClipEffects();

            foreach (VrcFuryActionData action in data.Actions)
            {
                if (action.Conditional)
                {
                    result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                        "vrcfury.action.condition", $"'{menuName}' skipped a platform or viewer specific {action.Class}."));
                    continue;
                }

                switch (action.Kind)
                {
                    case VrcFuryActionKind.Scale:
                        if (action.ObjectFileId != 0 && resolver.TryResolveTransform(action.ObjectFileId, out Transform scaleAsset)
                            && hierarchy.TryLive(source, scaleAsset, out Transform scaleTarget))
                        {
                            string path = ModularAvatarToggleResolver.PathWithin(root, scaleTarget);
                            for (int axis = 0; axis < 3; axis++)
                            {
                                on.Transforms.Add(new TransformEffect
                                {
                                    Path = path, Channel = TransformChannel.Scale, Axis = axis,
                                    Value = action.Scale, Multiply = true,
                                });
                            }
                        }
                        else
                        {
                            Count(result.DroppedActions, action.Class);
                        }
                        break;

                    case VrcFuryActionKind.AnimationClip:
                        AnimationClip clip = ReferencedAsset.Load<AnimationClip>(action.Clip.Guid, action.Clip.FileId);
                        if (clip == null || !resolver.TryResolveTransform(ownerFileId, out Transform owner)
                            || !hierarchy.TryLive(source, owner, out Transform live))
                        {
                            result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                                "vrcfury.clip.unresolved", $"'{menuName}' has a missing clip or owner."));
                            break;
                        }

                        ClipEffects effects = AnimationClipReader.Read(clip);
                        if (effects.OtherCurves != 0 || effects.AnimatedCurves != 0 || effects.IsEmpty)
                        {
                            result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                                "vrcfury.clip.unsupported", $"'{menuName}' skipped an empty, animated or unsupported clip."));
                            break;
                        }

                        ResolveBindings(effects, root, live, null, result, menuName);
                        on.Activated.AddRange(effects.Activated);
                        on.Deactivated.AddRange(effects.Deactivated);
                        on.ComponentEnables.AddRange(effects.ComponentEnables);
                        on.MaterialProperties.AddRange(effects.MaterialProperties);
                        on.BlendShapes.AddRange(effects.BlendShapes);
                        on.Transforms.AddRange(effects.Transforms);
                        break;

                    case VrcFuryActionKind.ObjectToggle:
                        AddObjectToggle(action, hierarchy, resolver, source, on, off, menuName, result);
                        break;

                    case VrcFuryActionKind.BlendShape:
                        AddBlendShape(action, hierarchy, resolver, source, on, menuName, result);
                        break;

                    case VrcFuryActionKind.MaterialProperty:
                        AddMaterialProperty(action, hierarchy, resolver, source, on, off, menuName, result);
                        break;

                    case VrcFuryActionKind.MaterialSwap:
                        Count(result.DroppedActions, "MaterialAction");
                        break;

                    default:
                        Count(result.DroppedActions, action.Class);
                        break;
                }
            }

            toggle.Choices.Add(new ResolvedChoice { Name = "OFF", Value = 0, Effects = off });
            toggle.Choices.Add(new ResolvedChoice { Name = "ON", Value = 1, Effects = on });

            List<string> ignored = new List<string>();
            if (data.HasTransition) ignored.Add("a transition animation");
            if (data.SeparateLocal) ignored.Add("a separate local state");
            if (data.SecurityEnabled) ignored.Add("the security lock");
            if (data.EnableDriveGlobalParam) ignored.Add("driving another parameter");
            if (ignored.Count > 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Approximated,
                    "vrcfury.toggle.animatorOnly",
                    $"'{menuName}' also has {string.Join(", ", ignored)}, which only exists while "
                    + "an animator runs. The control switches its on and off states directly."));
            }

            if (data.EnableExclusiveTag && !string.IsNullOrEmpty(data.ExclusiveTag))
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Approximated,
                    "vrcfury.exclusiveTag",
                    $"'{menuName}' shares the exclusive tag '{data.ExclusiveTag}', which turned "
                    + "the others off when it went on. Vixxy controls are independent, so more "
                    + "than one can be on at once."));
            }

            result.Resolved.Add(new VrcFuryToggle { Toggle = toggle, Source = source, PathRoot = root });
        }

        /// <summary>
        /// The hierarchy object a reference in this prefab's file stands for. The reference
        /// resolves to the prefab's own asset, or through the foreign-id table to another
        /// prefab's, and either is then located under where that prefab sits on the avatar.
        /// </summary>
        private static bool TryLocate(
            HierarchyLocator hierarchy, PrefabObjectResolver resolver, ConversionSource source,
            long fileId, out Transform live)
        {
            live = null;
            return fileId != 0L
                && resolver.TryResolveTransform(fileId, out Transform asset)
                && hierarchy.TryLive(source, asset, out live)
                && live != hierarchy.Root
                && live.IsChildOf(hierarchy.Root);
        }

        private static void AddObjectToggle(
            VrcFuryActionData action, HierarchyLocator hierarchy, PrefabObjectResolver resolver,
            ConversionSource source, ClipEffects on, ClipEffects off, string menuName,
            VrcFuryReadResult result)
        {
            // VRCFury itself does nothing for an action whose object was never set.
            if (action.ObjectFileId == 0L)
            {
                return;
            }

            Transform root = hierarchy.Root;
            if (!TryLocate(hierarchy, resolver, source, action.ObjectFileId, out Transform target))
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning,
                    "vrcfury.action.unresolved",
                    $"'{menuName}' switches an object that is not on this avatar. That switch "
                    + "was left out."));
                return;
            }

            bool onState;
            switch (action.Mode)
            {
                case VrcFuryObjectToggleMode.TurnOff:
                    onState = false;
                    break;
                case VrcFuryObjectToggleMode.Toggle:
                    onState = !target.gameObject.activeSelf;
                    break;
                default:
                    onState = true;
                    break;
            }

            string path = ModularAvatarToggleResolver.PathWithin(root, target);
            (onState ? on.Activated : on.Deactivated).Add(path);
            (onState ? off.Deactivated : off.Activated).Add(path);
        }

        private static void AddBlendShape(
            VrcFuryActionData action, HierarchyLocator hierarchy, PrefabObjectResolver resolver,
            ConversionSource source, ClipEffects on, string menuName, VrcFuryReadResult result)
        {
            if (string.IsNullOrEmpty(action.BlendShape))
            {
                return;
            }

            // Every skinned mesh on the avatar, as VRCFury's BlendshapeActionBuilder takes them
            // from the avatar object: a toggle kept in a prefab of its own has none of its own.
            Transform root = hierarchy.Root;
            List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
            if (action.AllRenderers)
            {
                renderers.AddRange(root.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            }
            else if (resolver.TryResolve(action.RendererFileId, out Object component)
                && component is SkinnedMeshRenderer asset
                && hierarchy.TryLive(source, asset.transform, out Transform live)
                && live.GetComponent<SkinnedMeshRenderer>() is SkinnedMeshRenderer single)
            {
                renderers.Add(single);
            }

            int found = 0;
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null || mesh.GetBlendShapeIndex(action.BlendShape) < 0)
                {
                    continue;
                }

                found++;
                on.BlendShapes.Add(new BlendShapeEffect
                {
                    Path = ModularAvatarToggleResolver.PathWithin(root, renderer.transform),
                    ShapeName = action.BlendShape,
                    Value = action.BlendShapeValue,
                });
            }

            if (found == 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning,
                    "vrcfury.action.unresolved",
                    $"'{menuName}' sets the blendshape '{action.BlendShape}', which no renderer "
                    + "on this avatar has. That part was left out."));
            }
        }

        private static void AddMaterialProperty(
            VrcFuryActionData action, HierarchyLocator hierarchy, PrefabObjectResolver resolver,
            ConversionSource source, ClipEffects on, ClipEffects off, string menuName, VrcFuryReadResult result)
        {
            if (string.IsNullOrEmpty(action.PropertyName) || action.PropertyName.Contains("."))
            {
                return;
            }

            // VRCFury itself does nothing for an action whose renderer was never set.
            if (!action.AffectAllMeshes && action.RendererObjectFileId == 0L && action.RendererFileId == 0L)
            {
                return;
            }

            Transform root = hierarchy.Root;
            List<Renderer> renderers = new List<Renderer>();
            if (action.AffectAllMeshes)
            {
                renderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
            }
            else
            {
                Transform asset = null;
                if (action.RendererObjectFileId != 0L)
                {
                    resolver.TryResolveTransform(action.RendererObjectFileId, out asset);
                }
                else if (action.RendererFileId != 0L
                    && resolver.TryResolve(action.RendererFileId, out Object component)
                    && component is Renderer referenced)
                {
                    asset = referenced.transform;
                }

                Renderer single = asset != null && hierarchy.TryLive(source, asset, out Transform live)
                    ? live.GetComponent<Renderer>()
                    : null;

                if (single != null)
                {
                    renderers.Add(single);
                }
            }

            if (renderers.Count == 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning,
                    "vrcfury.action.unresolved",
                    $"'{menuName}' sets the material property '{action.PropertyName}' on a "
                    + "renderer that is not on this avatar. That part was left out."));
                return;
            }

            VrcFuryMaterialPropertyType type = action.PropertyType;
            if (type == VrcFuryMaterialPropertyType.LegacyAuto)
            {
                type = DetectPropertyType(renderers, action.PropertyName);
                if (type == VrcFuryMaterialPropertyType.LegacyAuto)
                {
                    result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                        "vrcfury.action.unresolved",
                        $"'{menuName}' sets the material property '{action.PropertyName}' whose "
                        + "kind was left for VRCFury to detect, and no material here has it. "
                        + "That part was left out."));
                    return;
                }
            }

            foreach (Renderer renderer in renderers)
            {
                string path = ModularAvatarToggleResolver.PathWithin(root, renderer.transform);
                string typeName = renderer.GetType().FullName;

                if (type == VrcFuryMaterialPropertyType.Float)
                {
                    if (action.OffValue.HasValue)
                    {
                        off.MaterialProperties.Add(new MaterialPropertyEffect
                        {
                            Path = path, RendererTypeName = typeName,
                            PropertyName = action.PropertyName, Channel = -1, Value = action.OffValue.Value,
                        });
                    }

                    on.MaterialProperties.Add(new MaterialPropertyEffect
                    {
                        Path = path, RendererTypeName = typeName,
                        PropertyName = action.PropertyName, Channel = -1, Value = action.Value,
                    });
                    continue;
                }

                bool colour = type == VrcFuryMaterialPropertyType.Color;
                float[] values = colour ? action.ValueColor : action.ValueVector;
                for (int channel = 0; channel < 4; channel++)
                {
                    on.MaterialProperties.Add(new MaterialPropertyEffect
                    {
                        Path = path, RendererTypeName = typeName,
                        PropertyName = action.PropertyName, Channel = channel,
                        ColourChannel = colour, Value = values[channel],
                    });
                }
            }
        }

        /// <summary>
        /// What VRCFury does for a property whose kind was never recorded: ask the materials.
        /// </summary>
        private static VrcFuryMaterialPropertyType DetectPropertyType(
            List<Renderer> renderers, string propertyName)
        {
            foreach (Renderer renderer in renderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || material.shader == null)
                    {
                        continue;
                    }

                    int index = material.shader.FindPropertyIndex(propertyName);
                    if (index < 0)
                    {
                        continue;
                    }

                    switch (material.shader.GetPropertyType(index))
                    {
                        case UnityEngine.Rendering.ShaderPropertyType.Color:
                            return VrcFuryMaterialPropertyType.Color;
                        case UnityEngine.Rendering.ShaderPropertyType.Vector:
                            return VrcFuryMaterialPropertyType.Vector;
                        case UnityEngine.Rendering.ShaderPropertyType.Float:
                        case UnityEngine.Rendering.ShaderPropertyType.Range:
                        case UnityEngine.Rendering.ShaderPropertyType.Int:
                            return VrcFuryMaterialPropertyType.Float;
                        default:
                            return VrcFuryMaterialPropertyType.LegacyAuto;
                    }
                }
            }

            return VrcFuryMaterialPropertyType.LegacyAuto;
        }

        private static void ResolveFullController(
            VrcFuryFullControllerData data, long ownerFileId,
            HierarchyLocator hierarchy, PrefabObjectResolver resolver, ConversionSource source,
            VrcFuryReadResult result)
        {
            Transform pathRoot = hierarchy.Root;
            if (data.HasFaceTracking)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.fullController.faceTracking",
                    "Full Controller face tracking settings, including eye bone overrides, were dropped."));
            }

            // Menus and parameters, the way the base avatar's are read.
            VrcExpressionInventory inventory = new VrcExpressionInventory();
            foreach (VrcFuryMenuEntry entry in data.Menus)
            {
                VrcExpressionInventory loaded = ExpressionInventoryLoader.Load(
                    entry.Menu.Guid, entry.Menu.FileId, null, 0L);
                inventory.Menus.AddRange(loaded.Menus);
                inventory.Problems.AddRange(loaded.Problems);
            }

            foreach (VrcFuryAssetReference parameters in data.Parameters)
            {
                VrcExpressionInventory loaded = ExpressionInventoryLoader.Load(
                    null, 0L, parameters.Guid, parameters.FileId);
                inventory.Parameters.AddRange(loaded.Parameters);
                inventory.Problems.AddRange(loaded.Problems);
            }

            foreach (VrcExpressionAssetProblem problem in inventory.Problems)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning,
                    "vrcfury.fullController.assetMissing",
                    $"A VRCFury Full Controller names a {problem.Role} asset that could not be "
                    + $"read ({problem.Kind}): {(problem.Path.Length > 0 ? problem.Path : problem.Guid)}."));
            }

            long rootId = data.RootObjectOverrideFileId != 0L ? data.RootObjectOverrideFileId : ownerFileId;
            if (!resolver.TryResolveTransform(rootId, out Transform asset)
                || !hierarchy.TryLive(source, asset, out Transform owner))
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.fullController.owner", "The controller's binding root could not be resolved."));
                return;
            }

            int traced = 0;
            foreach (VrcFuryControllerEntry entry in data.Controllers)
            {
                if (entry.Type != VrcFuryControllerEntry.TypeFx)
                {
                    continue;
                }

                AnimatorController controller = ToggleResolver.LoadController(entry.Controller.Guid);
                if (controller == null)
                {
                    result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning,
                        "vrcfury.fullController.assetMissing",
                        $"A VRCFury Full Controller names an FX controller that is not in this "
                        + $"project: {entry.Controller.Guid}."));
                    continue;
                }

                foreach (ResolvedToggle toggle in ToggleResolver.Resolve(inventory, controller))
                {
                    foreach (ResolvedChoice choice in toggle.Choices)
                    {
                        ResolveBindings(choice.Effects, pathRoot, owner, data, result, toggle.MenuName);
                    }

                    if (data.IgnoreSaved)
                    {
                        toggle.Saved = false;
                    }

                    traced++;
                    result.Resolved.Add(new VrcFuryToggle
                    {
                        Toggle = toggle, Source = source, PathRoot = pathRoot,
                    });
                }
            }

            if (traced == 0 && inventory.ControlCount > 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.fullController.untraced",
                    $"A VRCFury Full Controller installs {inventory.ControlCount} menu controls, "
                    + "and none traced to a toggle layer in its FX controller."));
            }
        }

        // Resolve each clip binding relative to its owner, then each ancestor up to the avatar.
        private static void ResolveBindings(ClipEffects effects, Transform root, Transform owner,
            VrcFuryFullControllerData controller, VrcFuryReadResult result, string menuName)
        {
            int missing = 0;
            string Resolve(string path, System.Type required)
            {
                if (controller != null)
                {
                    path = RewritePath(path, controller.RewriteBindings);
                    if (path == null || (path.Length == 0 && controller.RootBindingsApplyToAvatar))
                    {
                        return path;
                    }
                }

                for (Transform from = path.StartsWith("/") ? root : owner; from != null; from = from.parent)
                {
                    Transform target = from;
                    foreach (string part in path.Split('/'))
                    {
                        if (part == "" || part == ".") continue;
                        target = part == ".." ? (target == root ? null : target.parent) : target.Find(part);
                        if (target == null) break;
                    }

                    if (target != null && (required == null || target.GetComponent(required) != null))
                    {
                        return ModularAvatarToggleResolver.PathWithin(root, target);
                    }

                    if (from == root) break;
                }

                missing++;
                return null;
            }

            string Locate(string path) => Resolve(path, null);
            effects.Activated = Rewritten(effects.Activated, Locate);
            effects.Deactivated = Rewritten(effects.Deactivated, Locate);
            effects.AnimatedRotationPaths = Rewritten(effects.AnimatedRotationPaths, Locate);
            effects.BlendShapes.RemoveAll(e => (e.Path = Resolve(e.Path, typeof(SkinnedMeshRenderer))) == null);
            effects.MaterialProperties.RemoveAll(e => (e.Path = Resolve(e.Path, typeof(Renderer))) == null);
            effects.ComponentEnables.RemoveAll(e => (e.Path = Resolve(e.Path,
                e.BindingType == typeof(MonoBehaviour) ? null : e.BindingType)) == null);
            effects.Transforms.RemoveAll(e => (e.Path = Locate(e.Path)) == null);
            foreach (TransformEffect effect in effects.Transforms)
            {
                effect.Multiply = effect.Channel == TransformChannel.Scale && effect.Path.Length == 0;
            }

            if (missing != 0)
            {
                result.Diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Dropped,
                    "vrcfury.binding.unresolved", $"'{menuName}' has {missing} missing clip targets."));
            }
        }

        private static string RewritePath(string path, List<VrcFuryBindingRewrite> rewrites)
        {
            foreach (VrcFuryBindingRewrite rewrite in rewrites)
            {
                string from = (rewrite.From ?? "").TrimEnd('/');
                string to = rewrite.To == "/" ? "/" : (rewrite.To ?? "").TrimEnd('/');
                if (from.Length != 0 && path != from && !path.StartsWith(from + "/")) continue;
                if (rewrite.Delete) return null;
                string suffix = from.Length == 0 ? path : path.Substring(from.Length).TrimStart('/');
                path = to.Length == 0 || suffix.StartsWith("/") ? suffix
                    : suffix.Length == 0 ? to : to == "/" ? "/" + suffix : to + "/" + suffix;
            }

            return path;
        }

        private static List<string> Rewritten(List<string> paths, System.Func<string, string> apply)
        {
            List<string> kept = new List<string>();
            foreach (string path in paths)
            {
                string rewritten = apply(path);
                if (rewritten != null)
                {
                    kept.Add(rewritten);
                }
            }

            return kept;
        }

        /// <summary>The item's own name: the last segment of a menu path.</summary>
        private static string MenuNameOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            int slash = path.LastIndexOf('/');
            return slash < 0 ? path : path.Substring(slash + 1);
        }

        private static void Count(Dictionary<string, int> counts, string key)
        {
            counts.TryGetValue(key, out int count);
            counts[key] = count + 1;
        }
    }
}
