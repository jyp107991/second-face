using System.Linq;
using SecondFace.Core.Npc;
using SecondFace.Game.World;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The bodies the game no longer shows stay out of the app (P13: they were two thirds of it). Everyone, the player too, is a
    /// Rocketbox person (the owner, 2026-11-01); the player bases of before, with their wardrobes and hair, and the first people are
    /// what the code falls back on where someone has none, which the whole library being built leaves nobody to do. For the build
    /// alone those fall back on a Rocketbox woman and man instead, so that nothing in the app names the old ones; the project's asset
    /// is put back after it, however the build ends. The editor's tests of the old bases go on as they are.
    /// </summary>
    public sealed class RetiredBodies : IPreprocessBuildWithReport
    {
        public const string Asset = "Assets/SecondFace/World/WorldAssets.asset", Woman = "Business_Female_01", Man = "Male_Adult_04";

        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            var a = AssetDatabase.LoadAssetAtPath<WorldAssets>(Asset);
            var missing = Missing(a);
            if (missing != null) { Debug.LogWarning($"RetiredBodies: the old bodies stay in the app: {missing}"); return; }
            var kept = EditorJsonUtility.ToJson(a);
            Swap(a);
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssetIfDirty(a);
            Debug.Log("RetiredBodies: the app carries Rocketbox people alone");
            void Back()
            {
                if (BuildPipeline.isBuildingPlayer) return;
                EditorApplication.update -= Back;
                EditorJsonUtility.FromJsonOverwrite(kept, a);
                EditorUtility.SetDirty(a);
                AssetDatabase.SaveAssetIfDirty(a);
            }
            EditorApplication.update += Back;
        }

        /// <summary>Why the old bodies are still needed (null: they are not): a person of the library without a body.</summary>
        public static string Missing(WorldAssets a)
        {
            if (a == null) return "no " + Asset;
            if (a.Rocketbox == null) return "no Rocketbox catalogue";
            var none = RbPeople.Everyone.Where(p => a.Rocketbox.Get(p.Id) == null).Select(p => p.Id).ToArray();
            if (none.Length > 0) return "no body for " + string.Join(", ", none.Take(5));
            return a.Rocketbox.Get(Woman) == null || a.Rocketbox.Get(Man) == null ? $"no {Woman} or {Man}" : null;
        }

        /// <summary>What the code falls back on, from the library.</summary>
        public static void Swap(WorldAssets a)
        {
            a.PlayerF = a.Rocketbox.Get(Woman);
            a.PlayerM = a.Walker = a.Rocketbox.Get(Man);
            a.Townsfolk = new GameObject[0];
        }
    }
}
