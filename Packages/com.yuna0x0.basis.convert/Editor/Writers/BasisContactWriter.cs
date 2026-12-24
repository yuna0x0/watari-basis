using System.Linq;
using Basis.Scripts.BasisSdk.Contacts;
using UnityEditor;
using UnityEngine;
using yuna0x0.Basis.Convert.Model;

namespace yuna0x0.Basis.Convert.Writers
{
    public static class BasisContactWriter
    {
        // A Basis capsule follows transform.up. A rotated capsule needs its own local axis.
        private static Transform Locate(Transform host, ContactPlan plan, bool create)
        {
            if (plan.Rotation == Quaternion.identity)
            {
                return host;
            }

            const string name = "Contact axis";
            foreach (Transform child in host)
            {
                if (child.name == name && child.localRotation == plan.Rotation
                    && child.localPosition == plan.Center && child.localScale == Vector3.one)
                {
                    return child;
                }
            }
            if (!create)
            {
                return null;
            }

            GameObject axis = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(axis, "Add contact axis");
            axis.transform.SetParent(host, false);
            axis.transform.localPosition = plan.Center;
            axis.transform.localRotation = plan.Rotation;
            return axis.transform;
        }

        public static Component Find(Transform host, ContactPlan plan, System.Collections.Generic.List<Component> found)
        {
            Transform target = Locate(host, plan, false);
            if (target == null)
            {
                return null;
            }
            if (plan.Receiver)
            {
                return target.GetComponents<BasisContactReceiver>().FirstOrDefault(c =>
                    !found.Contains(c) && c.parameter == plan.Parameter && c.tags != null
                    && c.tags.SequenceEqual(plan.Tags) && c.center == Center(plan));
            }
            return target.GetComponents<BasisContactSender>().FirstOrDefault(c =>
                !found.Contains(c) && c.tags != null && c.tags.SequenceEqual(plan.Tags)
                && c.center == Center(plan));
        }

        private static Vector3 Center(ContactPlan plan) =>
            plan.Rotation == Quaternion.identity ? plan.Center : Vector3.zero;

        public static Component Write(Transform host, ContactPlan plan, string undoName)
        {
            GameObject target = Locate(host, plan, true).gameObject;
            BasisContactShape shape = plan.Capsule ? BasisContactShape.Capsule : BasisContactShape.Sphere;
            Component written;
            if (plan.Receiver)
            {
                BasisContactReceiver receiver = Undo.AddComponent<BasisContactReceiver>(target);
                receiver.shape = shape;
                receiver.center = Center(plan);
                receiver.radius = plan.Radius;
                receiver.height = plan.Height;
                receiver.tags = plan.Tags;
                receiver.allowSelf = plan.AllowSelf;
                receiver.allowOthers = plan.AllowOthers;
                receiver.allowWorld = plan.AllowWorld;
                receiver.parameter = plan.Parameter;
                receiver.mode = plan.Mode switch
                {
                    ContactMode.OnEnter => BasisContactReceiverMode.OnEnter,
                    ContactMode.Proximity => BasisContactReceiverMode.Proximity,
                    _ => BasisContactReceiverMode.Constant,
                };
                written = receiver;
            }
            else
            {
                BasisContactSender sender = Undo.AddComponent<BasisContactSender>(target);
                sender.shape = shape;
                sender.center = Center(plan);
                sender.radius = plan.Radius;
                sender.height = plan.Height;
                sender.tags = plan.Tags;
                written = sender;
            }
            Undo.SetCurrentGroupName(undoName);
            EditorUtility.SetDirty(written);
            return written;
        }
    }
}
