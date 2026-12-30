using System.IO;
using System.Linq;
using System.Reflection;
using Basis.Scripts.BasisSdk.Constraints;
#if WATARI_HAS_COMMS
using Basis.Scripts.BasisSdk;
using HVR.Basis.Comms;
using HVR.Vixxy;
#endif
#if WATARI_LAYERED_COMMS
using Basis.Scripts.LayeredControl;
#endif
#if WATARI_TEST_MA && WATARI_TEST_NDMF && WATARI_TEST_BASIS_HOOK && WATARI_HAS_COMMS
using nadena.dev.modular_avatar.core;
#endif
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using yuna0x0.Basis.Convert.Mapping;
using yuna0x0.Basis.Convert.Model;
using yuna0x0.Basis.Convert.Pipeline;
using yuna0x0.Basis.Convert.Sources;

namespace yuna0x0.Basis.Convert.Tests
{
    public class MenuPropertyTests
    {
        private const string Fixtures = "Packages/com.yuna0x0.basis.convert/Tests/Editor/Fixtures/";
        private string _folder;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            string name = "WatariControls" + System.Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", name);
            _folder = "Assets/" + name;
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            AssetDatabase.DeleteAsset(_folder);
        }

        private void InstantiateText(string text)
        {
            string path = _folder + "/Test.prefab";
            File.WriteAllText(path, text);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            _root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }

        private string SaveClip(AnimationClip clip)
        {
            string path = _folder + "/Choice.anim";
            AssetDatabase.CreateAsset(clip, path);
            AssetDatabase.SaveAssetIfDirty(clip);
            return AssetDatabase.AssetPathToGUID(path);
        }

        private static void Curve(AnimationClip clip, string path, string property, float value)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property),
                AnimationCurve.Constant(0, 1, value));
        }

        private void WithActions(string id, bool disabled = false, string icon = null, bool retarget = false, bool nested = false)
        {
            string avatar = File.ReadAllText(Fixtures + "SampleAvatar/SampleAvatar.prefab")
                .Replace("  - component: {fileID: 100005}", "  - component: {fileID: 100005}\n  - component: {fileID: 110001}");
            if (nested)
            {
                avatar = avatar.Replace("  - component: {fileID: 110001}\n", "")
                    .Replace("  - component: {fileID: 400002}", "  - component: {fileID: 400002}\n  - component: {fileID: 110001}");
            }

            if (retarget)
            {
                avatar = avatar.Replace("TargetTransform: {fileID: 0}", "TargetTransform: {fileID: 200001}");
            }
            if (disabled)
            {
                avatar = avatar.Replace("  m_GameObject: {fileID: 400000}\n  m_Enabled: 1",
                    "  m_GameObject: {fileID: 400000}\n  m_Enabled: 0");
            }

            string toggle = File.ReadAllText(Fixtures + "SampleVrcFuryToggleOnly.prefab");
            toggle = toggle.Substring(toggle.IndexOf("--- !u!114", System.StringComparison.Ordinal));
            toggle = toggle.Substring(0, toggle.IndexOf("    - rid: 1002\n      type:", System.StringComparison.Ordinal))
                .Replace("Face/Long Lashes", "Action").Replace("slider: 1", "slider: 0");
            if (nested)
            {
                toggle = toggle.Replace("m_GameObject: {fileID: 100000}", "m_GameObject: {fileID: 400000}");
            }

            if (icon != null)
            {
                toggle = toggle.Replace("enableIcon: 0", "enableIcon: 1\n        icon:\n          id: " + icon);
            }

            InstantiateText(avatar.TrimEnd() + "\n" + toggle
                + "    - rid: 1002\n      type: {class: AnimationClipAction, ns: VF.Model.StateAction, asm: VRCFury}\n"
                + "      data:\n        clip:\n          id: " + id + "\n"
                + "    - rid: 1003\n      type: {class: ScaleAction, ns: VF.Model.StateAction, asm: VRCFury}\n"
                + "      data:\n        obj: {fileID: 200000}\n        scale: 1.5\n");
        }

        private static PlannedVixxyControl Action(AvatarConversionPlan plan) =>
            plan.VixxyControls.Single(c => c.Plan.MenuName == "Action");

        private AvatarConversionPlan WithShape(string field, bool inverted, int changeType)
        {
            string avatar = File.ReadAllText(Fixtures + "SampleVrmAvatar/SampleVrm10Avatar.prefab")
                .Replace("  - component: {fileID: 600001}", "  - component: {fileID: 600001}\n"
                    + "  - component: {fileID: 520002}\n  - component: {fileID: 520003}\n  - component: {fileID: 520004}");
            string menu = File.ReadAllText(Fixtures + "SampleClothing/SampleClothing.prefab");
            menu = menu.Substring(menu.IndexOf("--- !u!114 &520002", System.StringComparison.Ordinal))
                .Replace("fileID: 520000", "fileID: 600000").Replace("referencePath: Scarf", "referencePath: HairRoot");
            InstantiateText(avatar.TrimEnd() + "\n" + menu.TrimEnd()
                + "\n--- !u!114 &520004\nMonoBehaviour:\n  m_GameObject: {fileID: 600000}\n  m_Enabled: 1\n"
                + "  m_Script: {fileID: 11500000, guid: 2db441f589c3407bb6fb5f02ff8ab541, type: 3}\n"
                + $"  m_inverted: {(inverted ? 1 : 0)}\n  {field}:\n  - Object:\n"
                + "      referencePath: Face\n      targetObject: {fileID: 0}\n    ShapeName: BrowUp\n"
                + $"    ChangeType: {changeType}\n    Value: 48\n");
            var face = _root.transform.Find("Face").GetComponent<SkinnedMeshRenderer>();
            face.SetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("BrowUp"), 12f);
            return AvatarConversionPlanner.Plan(_root);
        }

        [TestCase("m_shapes", false)]
        [TestCase("Shapes", true)]
        public void ObjectAndShapeActionsShareOneControl(string field, bool inverted)
        {
            AvatarConversionPlan plan = WithShape(field, inverted, 1);
            var control = plan.VixxyControls.Single(c => c.Plan.Parameter == "Scarf");
            Assert.That(control.Plan.Activations.Single().Choices, Is.EqualTo(new[] {true, false}));
            var shape = control.Plan.Subjects.Single().BlendShapes.Single();
            Assert.That(shape.ShapeName, Is.EqualTo("BrowUp"));
            Assert.That(shape.Choices, Is.EqualTo(inverted ? new[] {48f, 12f} : new[] {12f, 48f}));
        }

        [Test]
        public void SharedMenuItemsProduceOneSelectorWithRestAndTwoActions()
        {
            string text = File.ReadAllText(Fixtures + "SampleClothing/SampleClothing.prefab");
            string extra = text.Substring(text.IndexOf("--- !u!114 &520002", System.StringComparison.Ordinal))
                .Replace("520002", "530002").Replace("520003", "530003").Replace("520000", "510000")
                .Replace("referencePath: Scarf", "referencePath: Scarf Toggle");
            InstantiateText(text.Replace("  - component: {fileID: 510001}", "  - component: {fileID: 510001}\n"
                + "  - component: {fileID: 530002}\n  - component: {fileID: 530003}") + "\n" + extra);
            var plan = AvatarConversionPlanner.Plan(_root);
            var selector = plan.VixxyControls.Single(c => c.Plan.Parameter == "Scarf").Plan;
            Assert.That(selector.ChoiceValues, Is.EqualTo(new[] {0, 1, 2}));
            Assert.That(selector.Activations, Has.Count.EqualTo(2));
            foreach (var activation in selector.Activations)
            {
                Assert.That(activation.Choices[0], Is.True);
                Assert.That(activation.Choices[1], Is.Not.EqualTo(activation.Choices[2]));
            }
        }

        [Test]
        public void MeshDeletionNeverBecomesAShapeWeight()
        {
            AvatarConversionPlan plan = WithShape("m_shapes", false, 0);
            Assert.That(plan.ToggleDiagnostics.HasCode("modularAvatar.shapeDelete"), Is.True);
            Assert.That(plan.VixxyControls.Single(c => c.Plan.Parameter == "Scarf").Plan.Subjects, Is.Empty);
        }

#if WATARI_TEST_MA && WATARI_TEST_NDMF && WATARI_TEST_BASIS_HOOK && WATARI_HAS_COMMS
        [TestCase(false)]
#if WATARI_LAYERED_COMMS
        [TestCase(true)]
#endif
        public void ShapeControlRestoresTheUnderlyingWeightAfterTheBasisBuild(bool withExpression)
        {
            var plan = WithShape("m_shapes", false, 1);
            Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.overlap"), Is.True);
            plan.VixxyControls.Single(c => c.Plan.Parameter == "Expression").Include = withExpression;
            AvatarConverter.Apply(plan, _root);
            PrefabUtility.UnpackPrefabInstance(_root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            int controls = _root.GetComponentsInChildren<HVRVixxyControl>(true).Length;
            int items = _root.GetComponentsInChildren<HVRVixxyMenuItem>(true).Length;
            Assert.That(_root.GetComponentsInChildren<ModularAvatarObjectToggle>(true), Has.Length.EqualTo(1));
            Assert.That(_root.GetComponentsInChildren<ModularAvatarShapeChanger>(true), Has.Length.EqualTo(1));
            var hook = System.Type.GetType("HVR.Basis.NDMF.BasisNDMFBuildHook, HVR.Basis.NDMF", true);
            using (new nadena.dev.ndmf.OverrideTemporaryDirectoryScope(null))
            {
                hook.GetMethod("BasisAvatarPrefabProcessor", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] {_root});
            }

            Assert.That(_root.GetComponentsInChildren<HVRVixxyControl>(true), Has.Length.EqualTo(controls));
            Assert.That(_root.GetComponentsInChildren<HVRVixxyMenuItem>(true), Has.Length.EqualTo(items));
            Assert.That(_root.GetComponentsInChildren<ModularAvatarObjectToggle>(true), Is.Empty);
            Assert.That(_root.GetComponentsInChildren<ModularAvatarShapeChanger>(true), Is.Empty);
            var control = _root.GetComponents<HVRVixxyControl>().Single(c =>
                new SerializedObject(c).FindProperty("address.path").stringValue == "Scarf");
            var face = _root.transform.Find("Face").GetComponent<SkinnedMeshRenderer>();
            int index = face.sharedMesh.GetBlendShapeIndex("BrowUp");
            Assert.That(face.GetBlendShapeWeight(index), Is.EqualTo(12f));
            if (withExpression)
            {
                var expression = _root.GetComponents<HVRVixxyControl>().Single(c => c != control);
                Material original = face.sharedMaterial;
                // Basis instances renderer.materials at runtime and releases them on destruction.
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                    @"^Instantiating material due to calling renderer\.material during edit mode\."));
                Actuate(expression, 2f);
                Assert.That(face.GetBlendShapeWeight(index), Is.EqualTo(75f));
                Assert.That(face.sharedMaterial, Is.Not.SameAs(original));
                Assert.That(face.sharedMaterial.GetColor("_EmissionColor"), Is.EqualTo(Color.red));
                Assert.That(original.GetColor("_EmissionColor"), Is.EqualTo(Color.black));
            }
            Actuate(control, 1f);
            Assert.That(face.GetBlendShapeWeight(index), Is.EqualTo(48f));
            Assert.That(_root.transform.Find("HairRoot").gameObject.activeSelf, Is.False);
            Actuate(control, 0f);
            Assert.That(face.GetBlendShapeWeight(index), Is.EqualTo(withExpression ? 75f : 12f));
            Assert.That(_root.transform.Find("HairRoot").gameObject.activeSelf, Is.True);
        }
#endif

        [Test]
        public void ClipAndScaleUseTheInstancesLocalValues()
        {
            AnimationClip clip = new AnimationClip();
            Curve(clip, "Tail", "m_LocalPosition.x", 5f);
            Curve(clip, "Tail", "localEulerAnglesRaw.z", 45f);
            Curve(clip, "", "m_LocalScale.y", 3f);
            WithActions(SaveClip(clip) + ":7400000");
            _root.transform.localScale = new Vector3(1, 2, 1);
            _root.transform.Find("Body").localScale = new Vector3(2, 4, 6);
            _root.transform.Find("Tail").localPosition = new Vector3(3, 2, 1);

            var properties = Action(AvatarConversionPlanner.Plan(_root)).Plan.Transforms;
            var scale = properties.Single(p => p.Path == "Body");
            Assert.That(scale.Choices[0], Is.EqualTo(new Vector3(2, 4, 6)));
            Assert.That(scale.Choices[1], Is.EqualTo(new Vector3(3, 6, 9)));
            var position = properties.Single(p => p.Property == "localPosition");
            Assert.That(position.Choices[0].x, Is.EqualTo(3));
            Assert.That(position.Choices[1].x, Is.EqualTo(5));
            Assert.That(properties.Single(p => p.Path == "").Choices[1].y, Is.EqualTo(6));
            Assert.That(properties.Single(p => p.Property == "localRotation").Choices[1].z,
                Is.EqualTo(45f).Within(0.001f));
        }

        [Test]
        public void AClothingClipResolvesOwnerAncestorAndAbsolutePaths()
        {
            AnimationClip clip = new AnimationClip();
            Curve(clip, "HairBone1", "m_LocalPosition.x", 1f);
            Curve(clip, "Tail", "m_LocalPosition.x", 2f);
            Curve(clip, "/Body", "m_LocalPosition.x", 3f);
            WithActions(SaveClip(clip), nested: true);
            var paths = Action(AvatarConversionPlanner.Plan(_root)).Plan.Transforms
                .Where(t => t.Property == "localPosition").Select(t => t.Path);
            Assert.That(paths, Is.EquivalentTo(new[] {"Hair/HairBone1", "Tail", "Body"}));
        }

        [Test]
        public void ADisabledUnswitchedRigStaysAbsentAndAMissingIconDoesNotDropTheControl()
        {
            AnimationClip clip = new AnimationClip();
            Curve(clip, "Tail", "m_LocalPosition.x", 3f);
            WithActions(SaveClip(clip), true, "1023456789abcdef1023456789abcdef");
            var plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.Rigs, Is.Empty);
            Assert.That(plan.Diagnostics.HasCode("physbone.disabled"), Is.True);
            Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.iconMissing"), Is.True);
            Assert.That(Action(plan).MenuIcon, Is.Null);
        }

        [Test]
        public void AnUnknownScriptCannotBorrowAPhysBoneSwitch()
        {
            WithActions(ScriptClip("Hair", 11500000, "1023456789abcdef1023456789abcdef", false));
            var plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.Rigs, Has.Count.EqualTo(1));
            Assert.That(Action(plan).Plan.Activations, Is.Empty);
            Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.componentSwitch.dropped"), Is.True);
        }

        [Test]
        public void ASubAssetIdMustMatchExactly()
        {
            AnimationClip clip = new AnimationClip();
            Curve(clip, "Tail", "m_LocalPosition.x", 3f);
            WithActions(SaveClip(clip) + ":-9007199254740993|Choice.anim|Other");
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.AllDiagnostics().HasCode("vrcfury.clip.unresolved"), Is.True);
            Assert.That(Action(plan).Plan.Transforms.Single().Path, Is.EqualTo("Body"));
        }

        [Test]
        public void EqualKeysWithCurvedTangentsAreNotAConstant()
        {
            AnimationClip clip = new AnimationClip();
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Tail", typeof(Transform), "m_LocalScale.x"),
                new AnimationCurve(new Keyframe(0, 1, 0, 1), new Keyframe(1, 1, -1, 0)));
            WithActions(SaveClip(clip));
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.AllDiagnostics().HasCode("vrcfury.clip.unsupported"), Is.True);
            Assert.That(Action(plan).Plan.Transforms.Single().Path, Is.EqualTo("Body"));
        }

#if WATARI_LAYERED_COMMS
        [Test]
        public void ASliderInterpolatesFromTheAuthoredValue()
        {
            AnimationClip clip = new AnimationClip();
            Curve(clip, "Tail", "m_LocalPosition.x", 5f);
            WithActions(SaveClip(clip));
            Transform tail = _root.transform.Find("Tail");
            tail.localPosition = new Vector3(3, 2, 1);
            var plan = AvatarConversionPlanner.Plan(_root);
            Action(plan).Plan.IsSlider = true;
            plan.Options.Motion = false;
            AvatarConverter.Apply(plan, _root);
            Actuate(Control(), 0.5f);
            Assert.That(tail.localPosition, Is.EqualTo(new Vector3(4, 2, 1)));
        }

        [Test]
        public void OnlyRootConditionsCanOverrideConvertedControls()
        {
            WithShape("m_shapes", false, 1);
            _root.transform.Find("Face").gameObject.AddComponent<HVRComponentCondition>();
            Assert.That(AvatarConversionPlanner.Plan(_root).ToggleDiagnostics.HasCode("vixxy.componentCondition"), Is.False);
            _root.AddComponent<HVRComponentCondition>().enabled = false;
            Assert.That(AvatarConversionPlanner.Plan(_root).ToggleDiagnostics.HasCode("vixxy.componentCondition"), Is.True);
        }
#endif

        [TestCase(1)]
        [TestCase(2)]
        public void AColliderSwitchRequiresExactlyOneMatchingComponent(int count)
        {
            AnimationClip clip = new AnimationClip();
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Hair", typeof(BoxCollider), "m_Enabled"),
                AnimationCurve.Constant(0, 1, 0));
            WithActions(SaveClip(clip));
            GameObject host = _root.transform.Find("Hair").gameObject;
            for (int i = 0; i < count; i++) host.AddComponent<BoxCollider>();
            var other = host.AddComponent<SphereCollider>();
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            if (count > 1)
            {
                Assert.That(Action(plan).Plan.Activations, Is.Empty);
                Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.componentSwitch.dropped"), Is.True);
                return;
            }

            Assert.That(Action(plan).Plan.Activations.Single().Target, Is.EqualTo(VixxyActivationTarget.Native));
#if WATARI_HAS_COMMS
            plan.Options.Motion = false;
            AvatarConverter.Apply(plan, _root);
            Actuate(Control(), 1);
            Assert.That(host.GetComponent<BoxCollider>().enabled, Is.False);
            Assert.That(other.enabled, Is.True);
#endif
        }

        [TestCase("FlipbookAction", "frame: 3", "_FlipbookCurrentFrame", 0f, 3.5f)]
        [TestCase("PoiyomiUVTileAction", "column: 3", "_UDIMDiscardRow0_3", 1f, 0f)]
        [TestCase("PoiyomiUVTileAction", "dissolve: 1\n        renamedMaterial: Hat", "_UVTileDissolveAlpha_Row0_0_Hat", 1f, 0f)]
        [TestCase("ShaderInventoryAction", "slot: 7", "_InventoryItem07Animated", 0f, 1f)]
        public void ShaderActionsWriteBothStates(string action, string fields, string property, float off, float on)
        {
            string text = File.ReadAllText(Fixtures + "SampleVrcFury.prefab")
                .Replace("class: MaterialPropertyAction", "class: " + action)
                .Replace("renderer2: {fileID: 300000}", "renderer: {fileID: 300002}\n        " + fields);
            InstantiateText(text);
            var plan = AvatarConversionPlanner.Plan(_root);
            var material = plan.VixxyControls.Single(c => c.Plan.MenuName == "Prop").Plan.Subjects
                .SelectMany(s => s.MaterialProperties).Single(p => p.PropertyName == property);
            Assert.That(material.Choices[0].x, Is.EqualTo(off));
            Assert.That(material.Choices[1].x, Is.EqualTo(on));
        }

        [Test]
        public void ALocalOnlyActionIsNotMadePublic()
        {
            string text = File.ReadAllText(Fixtures + "SampleVrcFury.prefab")
                .Replace("localOnly: 0", "localOnly: 1");
            InstantiateText(text);
            var plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.AllDiagnostics().HasCode("vrcfury.action.condition"), Is.True);
            Assert.That(plan.VixxyControls.Any(c => c.Plan.MenuName == "Prop"), Is.False);
        }

        [Test]
        public void AForeignComponentCannotSwitchTheRigOnItsObject()
        {
            AnimationClip clip = new AnimationClip();
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Hair", typeof(Light), "m_Enabled"),
                AnimationCurve.Constant(0, 1, 0));
            WithActions(SaveClip(clip));
            _root.transform.Find("Hair").gameObject.AddComponent<Light>();
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            Assert.That(plan.Rigs, Is.Not.Empty);
            Assert.That(Action(plan).Plan.Activations, Is.Empty);
            Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.componentSwitch.dropped"), Is.True);
        }

        [Test]
        public void DifferentScriptsOnTheSamePathKeepSeparateSwitches()
        {
            ResolvedToggle toggle = new ResolvedToggle();
            foreach (SourceComponentKind script in new[] { SourceComponentKind.VrcPhysBone, SourceComponentKind.VrcAimConstraint })
            {
                toggle.WhenOn.ComponentEnables.Add(new ComponentEnableEffect
                {
                    Path = "Hair", TypeName = "MonoBehaviour", Script = script, Enabled = true,
                });
            }
            Assert.That(ToggleToVixxyMapper.Map(toggle).Activations, Has.Count.EqualTo(2));
        }

        private string ScriptClip(string target, long fileId, string guid, bool enabled)
        {
            string reference = $"{{fileID: {fileId}, guid: {guid}, type: 3}}";
            string text = File.ReadAllText(Fixtures + "SampleAvatar/TailOn.anim")
                .Replace("attribute: m_IsActive", "attribute: m_Enabled")
                .Replace("path: Tail", "path: " + target)
                .Replace("classID: 1\n", "classID: 114\n")
                .Replace("script: {fileID: 0}", "script: " + reference);
            string path = _folder + "/Switch.anim";
            File.WriteAllText(path, enabled ? text.Replace("value: 0", "value: 1") : text);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.AssetPathToGUID(path);
        }

        [Test]
        public void ADisabledRigOnlyExistsWithItsEnablingSwitch()
        {
            WithActions(ScriptClip("Hair", 1661641543, KnownScriptIdentities.GuidVrcPhysBoneAssembly, true), true);
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            PlannedVixxyControl action = Action(plan);
            Assert.That(action.SourceRigs.Single(), Is.SameAs(plan.Rigs.Single()));
            Assert.That(action.Plan.Activations.Single().Choices, Is.EqualTo(new[] {false, true}));
            Assert.That(plan.SelectedRigCount, Is.EqualTo(plan.CanWriteVixxy ? 1 : 0));
            action.Include = false;
            Assert.That(plan.SelectedRigCount, Is.Zero);
            action.Include = true;
#if WATARI_HAS_COMMS
#if WATARI_LAYERED_COMMS
            action.Plan.DefaultValue = 1;
#endif
            plan.Options.Motion = false;
            var rig = AvatarConverter.Apply(plan, _root).Written.Single();
            Assert.That(rig.enabled, Is.False);
            Actuate(Control(), 1);
            Assert.That(rig.enabled, Is.True);
            Actuate(Control(), 0);
            Assert.That(rig.enabled, Is.False);
#endif
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AConstraintSwitchFollowsTheConvertedConstraint(bool retarget)
        {
            WithActions(ScriptClip("Tail", 1788371120, KnownScriptIdentities.GuidVrcConstraintAssembly, false),
                retarget: retarget);
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            var activation = Action(plan).Plan.Activations.Single();
            Assert.That(activation.Script, Is.EqualTo(SourceComponentKind.VrcRotationConstraint));
            Assert.That(activation.Choices, Is.EqualTo(new[] {true, false}));
#if WATARI_HAS_COMMS
            plan.Options.Motion = false;
            AvatarConverter.Apply(plan, _root);
            var constraint = _root.GetComponentInChildren<BasisRotationConstraint>(true);
            Assert.That(constraint.gameObject.name, Is.EqualTo(retarget ? "Body" : "Tail"));
            Assert.That(constraint.enabled, Is.True);
            Actuate(Control(), 1);
            Assert.That(constraint.enabled, Is.False);
#endif
        }

#if WATARI_HAS_COMMS
        private const string NetworkingPath = "Packages/dev.hai-vr.basis.comms/Prefabs/HVR.Networking.prefab";

        [Test]
        public void NetworkingAddedToTheInstanceSatisfiesTheCommsCheck()
        {
            var plan = WithShape("m_shapes", false, 1);
            Assert.That(plan.ToggleDiagnostics.HasCode("vixxy.commsMissing"), Is.True);
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(NetworkingPath), _root.transform);
            var rescanned = AvatarConversionPlanner.Plan(_root);
            Assert.That(rescanned.VixxyControls, Is.Not.Empty);
            Assert.That(rescanned.ToggleDiagnostics.HasCode("vixxy.commsMissing"), Is.False);
        }

        private HVRVixxyControl Control() => _root.GetComponents<HVRVixxyControl>()
            .Single(c => new SerializedObject(c).FindProperty("address.path").stringValue.StartsWith("VF/Action#"));

        internal static void Actuate(HVRVixxyControl control, float value)
        {
            var avatar = control.GetComponentInParent<BasisAvatar>();
            var orchestrator = avatar.GetComponentInChildren<HVRVixxyOrchestrator>(true);
            if (orchestrator == null)
            {
                var networking = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(NetworkingPath), avatar.transform);
                var comms = networking.GetComponent("HVRAvatarComms");
                comms.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(comms, null);
                avatar.NotifyAvatarReady(false);
                orchestrator = avatar.GetComponentInChildren<HVRVixxyOrchestrator>(true);
                orchestrator.Simulate();
                orchestrator.Apply();
            }

            orchestrator.VariableStore.Submit(HVRAddress.AddressToId(control.CalculateAddress()), value);
            orchestrator.Simulate();
            orchestrator.Apply();
#if WATARI_LAYERED_COMMS
            avatar.GetComponent<BasisLayeredControl>().Apply();
#endif
        }

        [Test]
        public void VixxyAppliesQuaternionPositionAndScaleAndCollectsTheIcon()
        {
            string path = _folder + "/Icon.asset";
            var texture = new Texture2D(2, 2);
            AssetDatabase.CreateAsset(texture, path);
            AnimationClip clip = new AnimationClip();
            Quaternion turn = Quaternion.Euler(20, 65, 0);
            for (int i = 0; i < 4; i++) Curve(clip, "Tail", "m_LocalRotation." + "xyzw"[i], turn[i]);
            Curve(clip, "Tail", "m_LocalPosition.x", 4);
            WithActions(SaveClip(clip), false, AssetDatabase.AssetPathToGUID(path));
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(_root);
            plan.Options.Motion = false;
            AvatarConverter.Apply(plan, _root);
            Transform tail = _root.transform.Find("Tail");
            Quaternion before = tail.localRotation;
            var control = Control();
            Actuate(control, 1);
            Assert.That(Quaternion.Angle(tail.localRotation, turn), Is.LessThan(0.1));
            Assert.That(tail.localPosition.x, Is.EqualTo(4));
            Assert.That(_root.transform.Find("Body").localScale, Is.EqualTo(Vector3.one * 1.5f));
            Actuate(control, 0);
            Assert.That(Quaternion.Angle(tail.localRotation, before), Is.LessThan(0.1));
            Assert.That(_root.GetComponents<HVRVixxyMenuItem>().Any(item => item.ListAssets().Contains(texture)), Is.True);
        }
#endif
    }
}
