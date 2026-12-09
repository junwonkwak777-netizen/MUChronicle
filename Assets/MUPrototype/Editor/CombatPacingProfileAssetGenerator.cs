#if UNITY_EDITOR
using System.IO;
using MUPrototype.Battle.Runtime;
using UnityEditor;
using UnityEngine;

namespace MUPrototype.Editor
{
    [InitializeOnLoad]
    static class CombatPacingProfileAssetGenerator
    {
        const string Folder = "Assets/MUPrototype/Data/CombatPacing";
        static CombatPacingProfileAssetGenerator() => EditorApplication.delayCall += EnsureAssets;

        [MenuItem("MU Prototype/Battle/Create Default Pacing Profiles")]
        static void EnsureAssets()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            Create("Fast", CombatPacingMode.Fast);
            Create("Normal", CombatPacingMode.Normal);
            Create("Presentation", CombatPacingMode.Presentation);
            AssetDatabase.SaveAssets();
        }

        static void Create(string name, CombatPacingMode mode)
        {
            string path = $"{Folder}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<CombatPacingProfile>(path)) return;
            var asset = ScriptableObject.CreateInstance<CombatPacingProfile>();
            asset.ApplyDefaults(mode);
            AssetDatabase.CreateAsset(asset, path);
        }
    }
}
#endif
