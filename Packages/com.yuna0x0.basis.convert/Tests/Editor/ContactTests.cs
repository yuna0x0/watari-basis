using System.Collections.Generic;
using Basis.Scripts.BasisSdk.Contacts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using yuna0x0.Basis.Convert.Mapping;
using yuna0x0.Basis.Convert.Model;
using yuna0x0.Basis.Convert.Pipeline;
using yuna0x0.Basis.Convert.Reporting;
using yuna0x0.Basis.Convert.Sources;
using yuna0x0.Basis.Convert.Writers;

namespace yuna0x0.Basis.Convert.Tests
{
    public class ContactTests
    {
        private const string Path =
            "Packages/com.yuna0x0.basis.convert/Tests/Editor/Fixtures/SampleContacts.prefab";
        private GameObject _instance;

        [TearDown]
        public void TearDown()
        {
            if (_instance != null)
            {
                Object.DestroyImmediate(_instance);
            }
        }

        [Test]
        public void FiltersAndReceiverModesSurviveConversion()
        {
            AvatarConversionPlan plan = AvatarConversionPlanner.Plan(Path);
            Assert.That(plan.ContactsFound, Is.EqualTo(3));
            Assert.That(plan.TotalSelected, Is.EqualTo(2));
            Assert.That(plan.AllDiagnostics().HasCode("contact.shape"), Is.True);
            Assert.That(plan.SelectedDiagnostics().HasCode("contact.materials"), Is.True);
            Assert.That(plan.SelectedDiagnostics().HasCode("contact.advancedParameters"), Is.True);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            var result = AvatarConverter.Apply(plan, _instance);
            Assert.That(result.ContactsWritten, Is.EqualTo(2));
            var receiver = _instance.GetComponent<BasisContactReceiver>();
            Assert.That(receiver.mode, Is.EqualTo(BasisContactReceiverMode.Proximity));
            Assert.That(receiver.tags, Is.EqualTo(new[] { "Hand", "Custom" }));
            Assert.That(receiver.parameter, Is.EqualTo("Touch"));
            Assert.That(receiver.allowSelf, Is.False);
            Assert.That(receiver.allowOthers, Is.True);
            Assert.That(receiver.allowWorld, Is.False);
            var sender = _instance.GetComponentInChildren<BasisContactSender>();
            sender.GetWorldSegment(out Vector3 a, out Vector3 b, out float radius);
            Assert.That(radius, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(Mathf.Abs(a.x - b.x), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(a.y, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(b.y, Is.EqualTo(a.y).Within(0.0001f));
            string report = ConversionReport.Write(plan, result);
            Assert.That(report, Does.Contain("Selected: 2"));
            Assert.That(report, Does.Contain("Written: 2"));
            TestContext.WriteLine(report);
        }

        [Test]
        public void ReplacingOneContactKeepsOtherContactsAndReusesTheAxis()
        {
            var plan = AvatarConversionPlanner.Plan(Path);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            var other = _instance.AddComponent<BasisContactReceiver>();
            other.parameter = "Other";
            AvatarConverter.Apply(plan, _instance);
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Has.Count.EqualTo(2));
            plan.Contacts.Find(c => c.Plan.Receiver).Include = false;
            Assert.That(plan.SelectedDiagnostics().HasCode("contact.materials"), Is.False);
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Has.Count.EqualTo(1));
            AvatarConverter.RemoveReplaceable(plan, _instance, "Replace");
            Assert.That(AvatarConverter.Apply(plan, _instance).TotalWritten, Is.EqualTo(1));
            Assert.That(_instance.transform.childCount, Is.EqualTo(1));
            Assert.That(_instance.GetComponentsInChildren<BasisContactSender>(), Has.Length.EqualTo(1));
            Assert.That(_instance.GetComponents<BasisContactReceiver>(), Has.Length.EqualTo(2));
            Assert.That(other != null, Is.True);
            plan.Options.Contacts = false;
            Assert.That(plan.TotalSelected, Is.Zero);
            Assert.That(plan.SelectedDiagnostics().HasCode("contact.shape"), Is.False);
            Assert.That(plan.AllDiagnostics().HasCode("contact.shape"), Is.True);
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Is.Empty);
            Assert.That(ConversionReport.Write(plan), Does.Contain("Left out by choice: contacts"));
        }

        [Test]
        public void ReplacementMatchesEachReceiverOnceAndLeavesOtherTagsAndCentres()
        {
            var plan = AvatarConversionPlanner.Plan(Path);
            var receiver = plan.Contacts.Find(c => c.Plan.Receiver);
            plan.Contacts.Find(c => !c.Plan.Receiver).Include = false;
            plan.Contacts.Add(new PlannedContact
            {
                Source = receiver.Source, SourceHost = receiver.SourceHost, Plan = receiver.Plan,
            });
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            BasisContactReceiver Add(Vector3 centre, params string[] tags)
            {
                var component = _instance.AddComponent<BasisContactReceiver>();
                component.center = centre;
                component.parameter = receiver.Plan.Parameter;
                component.tags = tags;
                return component;
            }

            var offset = Add(Vector3.right, receiver.Plan.Tags);
            var differentTags = Add(receiver.Plan.Center, "Other");
            var first = Add(receiver.Plan.Center, receiver.Plan.Tags);
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Is.EqualTo(new[] { first }));
            var second = Add(receiver.Plan.Center, receiver.Plan.Tags);
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Is.EquivalentTo(new[] { first, second }));
            AvatarConverter.RemoveReplaceable(plan, _instance, "Replace");
            Assert.That(_instance.GetComponents<BasisContactReceiver>(), Is.EquivalentTo(new[] { offset, differentTags }));
        }

        [TestCase(0, BasisContactReceiverMode.Constant)]
        [TestCase(1, BasisContactReceiverMode.OnEnter)]
        [TestCase(2, BasisContactReceiverMode.Proximity)]
        public void PairedContactsUseTheSameTagsAndTheNamedReceiverMode(int mode, BasisContactReceiverMode expected)
        {
            var doc = UnityYamlScanner.Scan(new[]
            {
                "--- !u!114 &1", "MonoBehaviour:", $"  receiverType: {mode}", "  contentTypes: 3",
                "  collisionTags:", "  - HandR", "  - ' '", "  - ' FootR'", "  - Other",
            })[0];
            _instance = new GameObject("Pair");
            var log = new List<ConversionDiagnostic>();
            var sender = VrcContactMapper.Map(VrcContactReader.Read(doc, false), log);
            var receiver = VrcContactMapper.Map(VrcContactReader.Read(doc, true), log);
            Assert.That(log, Is.Empty);
            Assert.That(receiver.Diagnostics.HasCode("contact.tags"), Is.True);
            var sent = (BasisContactSender)BasisContactWriter.Write(_instance.transform, sender, "Sender");
            var received = (BasisContactReceiver)BasisContactWriter.Write(_instance.transform, receiver, "Receiver");
            Assert.That(sent.tags, Is.EqualTo(new[] { BasisContactTags.HandRight, "Other" }));
            Assert.That(received.tags, Is.EqualTo(sent.tags));
            Assert.That(received.mode, Is.EqualTo(expected));
            Assert.That(received.allowSelf && received.allowOthers && received.allowWorld, Is.True);
        }

        [Test]
        public void MissingContactHostIsReportedAndCannotReplaceAnExistingReceiver()
        {
            var plan = AvatarConversionPlanner.Plan(Path);
            var receiver = plan.Contacts.Find(c => c.Plan.Receiver);
            receiver.SourceHost = null;
            plan.Contacts.Find(c => !c.Plan.Receiver).Include = false;
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            var existing = _instance.AddComponent<BasisContactReceiver>();
            existing.parameter = receiver.Plan.Parameter;
            existing.tags = receiver.Plan.Tags;
            Assert.That(AvatarConverter.FindReplaceable(plan, _instance), Is.Empty);
            var result = AvatarConverter.Apply(plan, _instance);
            Assert.That(result.ContactsSkipped, Is.EqualTo(1));
            Assert.That(result.ContactsWritten, Is.Zero);
            Assert.That(result.Diagnostics.HasCode("apply.unresolved"), Is.True);
            Assert.That(_instance.GetComponents<BasisContactReceiver>(), Is.EqualTo(new[] { existing }));
        }

        [Test]
        public void UndoRemovesBothContactsAndTheCapsuleAxis()
        {
            var plan = AvatarConversionPlanner.Plan(Path);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            AvatarConverter.Apply(plan, _instance);
            Undo.PerformUndo();
            Assert.That(_instance.GetComponent<BasisContactReceiver>(), Is.Null);
            Assert.That(_instance.transform.childCount, Is.Zero);
        }

        [Test]
        public void BodyTagsMatchBasisAndIndividualFingersStaySpecific()
        {
            var doc = UnityYamlScanner.Scan(new[]
            {
                "--- !u!114 &1", "MonoBehaviour:", "  collisionTags:", "  - HandL", "  - HandR",
                "  - FingerL", "  - FingerR", "  - FootL", "  - FootR", "  - FingerIndexL", "  - HandLamp",
            })[0];
            var plan = VrcContactMapper.Map(VrcContactReader.Read(doc, true), new List<ConversionDiagnostic>());
            Assert.That(plan.Tags, Is.EqualTo(new[]
            {
                BasisContactTags.HandLeft, BasisContactTags.HandRight, BasisContactTags.FingerLeft,
                BasisContactTags.FingerRight, BasisContactTags.FootLeft, BasisContactTags.FootRight,
                "FingerIndexL", "HandLamp",
            }));
            Assert.That(plan.Diagnostics.HasCode("contact.finger"), Is.True);
            Assert.That(plan.Diagnostics.HasCode("contact.tagCase"), Is.True);
        }

        [Test]
        public void ContactLimitsAndWorldOnlyFilterAreExplicit()
        {
            var source = new VrcContactData
            {
                Receiver = true, Enabled = true, ContentTypes = 2, AllowSelf = true, AllowOthers = true,
                Shape = 1, Height = 12, Radius = 6, Parameter = new string('x', 129),
            };
            for (int i = 0; i < 17; i++) source.Tags.Add($"Tag{i}");
            var log = new List<ConversionDiagnostic>();
            var plan = VrcContactMapper.Map(source, log);
            Assert.That(plan.AllowSelf || plan.AllowOthers, Is.False);
            Assert.That(plan.AllowWorld, Is.True);
            Assert.That(plan.Height, Is.EqualTo(BasisContacts.MaxHeight));
            Assert.That(plan.Radius, Is.EqualTo(BasisContacts.MaxRadius));
            Assert.That(plan.Tags, Has.Length.EqualTo(BasisContacts.MaxTagsPerComponent));
            Assert.That(plan.Diagnostics.HasCode("contact.tags"), Is.True);
            Assert.That(plan.Diagnostics.HasCode("contact.size"), Is.True);
            Assert.That(plan.Diagnostics.HasCode("contact.parameterLength"), Is.True);
            source.Receiver = false;
            Assert.That(VrcContactMapper.Map(source, log), Is.Null);
            Assert.That(log.HasCode("contact.contentTypes"), Is.True);
        }

        [TestCase("  collisionTags: []", "contact.noTags")]
        [TestCase("  localOnly: 1", "contact.localOnly")]
        [TestCase("  receiverType: 9", "contact.mode")]
        [TestCase("  contentTypes: 0", "contact.contentTypes")]
        [TestCase("  m_Enabled: 0", "contact.disabled")]
        public void UnsupportedContactsCannotBecomeUnfilteredReceivers(string field, string code)
        {
            var doc = UnityYamlScanner.Scan(new[] { "--- !u!114 &1", "MonoBehaviour:", field })[0];
            var log = new List<ConversionDiagnostic>();
            Assert.That(VrcContactMapper.Map(VrcContactReader.Read(doc, true), log), Is.Null);
            Assert.That(log.HasCode(code), Is.True);
        }

        [Test]
        public void OnEnterUsesTheNamedRootAndReportsThePulse()
        {
            var doc = UnityYamlScanner.Scan(new[]
            {
                "--- !u!114 &1", "MonoBehaviour:", "  m_GameObject: {fileID: 2}",
                "  rootTransform: {fileID: 3}", "  receiverType: 1", "  collisionTags:", "  - Finger",
            })[0];
            var plan = VrcContactMapper.Map(VrcContactReader.Read(doc, true), new List<ConversionDiagnostic>());
            Assert.That(plan.Host, Is.EqualTo(3));
            Assert.That(plan.Mode, Is.EqualTo(ContactMode.OnEnter));
            Assert.That(plan.Diagnostics.HasCode("contact.onEnter"), Is.True);
        }
    }
}
