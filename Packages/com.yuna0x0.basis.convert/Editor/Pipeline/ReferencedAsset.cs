using UnityEditor;
using UnityEngine;

namespace yuna0x0.Basis.Convert.Pipeline
{
    internal static class ReferencedAsset
    {
        // A model or controller can contain several clips with the same asset GUID.
        internal static T Load<T>(string guid, long fileId) where T : Object
        {
            if (string.IsNullOrEmpty(guid))
            {
                return null;
            }

            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            if (fileId == 0)
            {
                return AssetDatabase.LoadMainAssetAtPath(path) as T;
            }

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is T value && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out _, out long id)
                    && id == fileId)
                {
                    return value;
                }
            }

            return null;
        }
    }
}
