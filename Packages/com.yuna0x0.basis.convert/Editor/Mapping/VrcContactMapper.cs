using System.Collections.Generic;
using UnityEngine;
using yuna0x0.Basis.Convert.Model;

namespace yuna0x0.Basis.Convert.Mapping
{
    public static class VrcContactMapper
    {
        private static string BodyTag(string tag) => tag switch
        {
            "HandL" => "HandLeft",
            "HandR" => "HandRight",
            "FingerL" => "FingerLeft",
            "FingerR" => "FingerRight",
            "FootL" => "FootLeft",
            "FootR" => "FootRight",
            _ => tag,
        };

        private static bool IndividualFinger(string tag)
        {
            string name = tag.EndsWith("L") || tag.EndsWith("R") ? tag.Substring(0, tag.Length - 1) : tag;
            return name == "FingerIndex" || name == "FingerMiddle" || name == "FingerRing" || name == "FingerLittle";
        }

        public static ContactPlan Map(VrcContactData source, List<ConversionDiagnostic> skipped)
        {
            ContactPlan Drop(string code, string message)
            {
                skipped.Add(DiagnosticSeverity.Dropped, code, message);
                return null;
            }

            if (!source.Enabled)
            {
                skipped.Add(DiagnosticSeverity.Mapped, "contact.disabled", "A disabled contact was skipped.");
                return null;
            }
            if (source.Shape != 0 && source.Shape != 1)
            {
                return Drop("contact.shape", "Only sphere and capsule contacts can be written.");
            }
            if (source.LocalOnly)
            {
                return Drop("contact.localOnly", "Basis cannot restrict a contact to the local avatar.");
            }
            if (source.Receiver && (source.ReceiverType < 0 || source.ReceiverType > 2))
            {
                return Drop("contact.mode", $"Unknown receiver mode {source.ReceiverType}.");
            }
            bool avatars = (source.ContentTypes & 1) != 0;
            bool world = (source.ContentTypes & 2) != 0;
            if ((!avatars && !world) || (!source.Receiver && !(avatars && world)))
            {
                return Drop("contact.contentTypes", "The contact's content filter cannot be preserved.");
            }

            // An empty Basis receiver filter matches every tag. VRChat requires an intersection.
            List<string> tags = new List<string>();
            for (int i = 0; i < Mathf.Min(16, source.Tags.Count); i++)
            {
                string tag = source.Tags[i];
                if (!string.IsNullOrWhiteSpace(tag) && tag == tag.Trim())
                {
                    tags.Add(BodyTag(tag));
                }
            }
            if (tags.Count == 0)
            {
                return Drop("contact.noTags", "A contact had no matching tags that Basis can use.");
            }

            ContactPlan plan = new ContactPlan
            {
                Host = source.Root != 0 ? source.Root : source.Owner,
                Receiver = source.Receiver,
                Capsule = source.Shape == 1,
                Center = source.Position,
                Radius = Mathf.Clamp(source.Radius, 0f, 5f),
                Height = Mathf.Clamp(source.Height, 0f, 10f),
                Tags = tags.ToArray(),
                AllowSelf = avatars && source.AllowSelf,
                AllowOthers = avatars && source.AllowOthers,
                AllowWorld = world,
                Mode = (ContactMode)source.ReceiverType,
                Parameter = source.Parameter ?? string.Empty,
            };
            if (plan.Capsule && Mathf.Abs((source.Rotation * Vector3.up).y) < 0.999999f)
            {
                plan.Rotation = source.Rotation.normalized;
            }
            if (tags.Exists(tag => tag != tag.ToUpperInvariant() || tag != tag.ToLowerInvariant()))
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Approximated, "contact.tagCase",
                    "Basis matches tags without regard to case. Tags differing only in case can trigger each other.");
            }
            if (source.Receiver && avatars && tags.Exists(IndividualFinger))
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Approximated, "contact.finger",
                    "Individual finger tags need matching senders. Basis body contacts identify the hand only.");
            }
            if (tags.Count != source.Tags.Count)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Dropped, "contact.tags",
                    "Blank tags, tags with surrounding whitespace and entries after the first 16 were dropped.");
            }
            if (plan.Radius != source.Radius || (plan.Capsule && plan.Height != source.Height))
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Approximated, "contact.size",
                    "The contact dimensions were clamped to the Basis limits.");
            }
            if (source.Receiver && plan.Mode == ContactMode.OnEnter)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Approximated, "contact.onEnter",
                    "Basis pulses for 0.2 seconds on entry without a minimum velocity.");
            }
            if (source.Receiver && source.FaceProximity)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Dropped, "contact.faceProximity",
                    "The receiver's face proximity setting was dropped.");
            }
            if (source.Receiver && source.MaterialWrites)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Dropped, "contact.materials",
                    "Receiver material writes were dropped.");
            }
            if (source.Receiver && source.AdvancedParameters)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Dropped, "contact.advancedParameters",
                    "The receiver's additional sender and collision parameters were dropped.");
            }
            if (source.Receiver && plan.Parameter.Length > 128)
            {
                plan.Diagnostics.Add(DiagnosticSeverity.Dropped, "contact.parameterLength",
                    "HVR Basis Comms ignores receiver parameters longer than 128 characters.");
            }
            return plan;
        }
    }
}
