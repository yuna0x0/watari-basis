using UnityEngine;
using yuna0x0.Basis.Convert.Model;

namespace yuna0x0.Basis.Convert.Sources
{
    public static class VrcContactReader
    {
        public static VrcContactData Read(UnityYamlDocument document, bool receiver)
        {
            document.TryGetTopLevelFileIdReference("m_GameObject", out long owner);
            document.TryGetTopLevelFileIdReference("rootTransform", out long root);
            document.TryGetVector3("position", out Vector3 center);
            VrcContactData contact = new VrcContactData
            {
                Owner = owner,
                Root = root,
                Enabled = document.IsEnabled,
                Receiver = receiver,
                Position = center,
                Rotation = document.TryGetQuaternion("rotation", out Quaternion rotation)
                    ? rotation : Quaternion.identity,
                Radius = document.TryGetFloat("radius", out float radius) ? radius : 0.5f,
                Height = document.TryGetFloat("height", out float height) ? height : 2f,
                Shape = document.TryGetInt("shapeType", out int shape) ? shape : 0,
                ReceiverType = document.TryGetInt("receiverType", out int mode) ? mode : 0,
                ContentTypes = document.TryGetInt("contentTypes", out int types) ? types : -1,
                AllowSelf = !document.TryGetBool("allowSelf", out bool self) || self,
                AllowOthers = !document.TryGetBool("allowOthers", out bool others) || others,
                LocalOnly = document.TryGetBool("localOnly", out bool local) && local,
                FaceProximity = document.TryGetBool("useFaceProximity", out bool face) && face,
                MaterialWrites = document.TryGetBool("writeToMaterials", out bool write) && write,
                AdvancedParameters = document.TryGetInt("advancedParameters", out int flags) && flags != 0,
                Parameter = UnityYamlValues.DecodeString(document.GetTopLevelValue("parameter")),
            };

            if (document.TryGetTopLevelBlock("collisionTags", out var lines))
            {
                foreach (UnityYamlBlock entry in UnityYamlBlock.Of(lines).Entries())
                {
                    contact.Tags.Add(UnityYamlValues.DecodeString(entry.Lines[0].Trim()));
                }
            }
            return contact;
        }
    }
}
