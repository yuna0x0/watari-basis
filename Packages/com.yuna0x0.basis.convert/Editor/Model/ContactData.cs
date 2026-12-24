using System.Collections.Generic;
using UnityEngine;

namespace yuna0x0.Basis.Convert.Model
{
    public sealed class VrcContactData
    {
        public long Owner, Root;
        public bool Receiver, Enabled, LocalOnly;
        public int Shape, ReceiverType, ContentTypes;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Radius, Height;
        public List<string> Tags = new List<string>();
        public bool AllowSelf, AllowOthers, FaceProximity, MaterialWrites, AdvancedParameters;
        public string Parameter;
    }

    public enum ContactMode { Constant, OnEnter, Proximity }

    public sealed class ContactPlan
    {
        public long Host;
        public bool Receiver, Capsule;
        public Vector3 Center;
        public Quaternion Rotation = Quaternion.identity;
        public float Radius, Height;
        public string[] Tags;
        public bool AllowSelf, AllowOthers, AllowWorld;
        public ContactMode Mode;
        public string Parameter;
        public List<ConversionDiagnostic> Diagnostics = new List<ConversionDiagnostic>();
    }
}
