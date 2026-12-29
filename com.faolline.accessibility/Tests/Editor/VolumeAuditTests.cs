using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class VolumeAuditTests
    {
        private const string Folder = "Assets/__VolumeAuditTests";
        private string _record;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__VolumeAuditTests");
            _record = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
            System.IO.File.Delete(_record);
        }

        private static void Prefab(string name, System.Action<GameObject> build)
        {
            var go = new GameObject(name);
            try
            {
                build(go);
                PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{name}.prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ASoundThatFollowsNoVolume_IsFound()
        {
            var music = AssetDatabase.LoadAssetAtPath<VolumeCategory>("Packages/com.faolline.accessibility/Volumes/Music.asset")
                        ?? AssetDatabase.LoadAssetAtPath<VolumeCategory>("Assets/FaollineGraphEcosystem/com.faolline.accessibility/Volumes/Music.asset");
            Assert.IsNotNull(music, "the preset ships");
            Prefab("bare", go => go.AddComponent<AudioSource>());
            Prefab("nocategory", go => { go.AddComponent<AudioSource>(); go.AddComponent<VolumedSource>(); });
            Prefab("followed", go => { go.AddComponent<AudioSource>(); go.AddComponent<VolumedSource>().Category = music; });

            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, new AuditRecord(_record), new IAccessibilityCheck[] { new UnfollowedSoundCheck() })[0];

            CollectionAssert.AreEquivalent(new[] { Folder + "/bare.prefab", Folder + "/nocategory.prefab" },
                group.Findings.Select(f => f.AssetPath));
        }

        [Test]
        public void TheReadyCategories_ShipWithFixedIds()
        {
            var ids = AssetDatabase.FindAssets("t:" + nameof(VolumeCategory), new[] { PresetFolder() })
                .Select(g => AssetDatabase.LoadAssetAtPath<VolumeCategory>(AssetDatabase.GUIDToAssetPath(g)).Id).ToList();

            CollectionAssert.AreEquivalent(new[]
            {
                "faolline.music", "faolline.effects", "faolline.ambience", "faolline.speech", "faolline.interface",
                "faolline.narration", "faolline.voicechat"
            }, ids);
        }

        [Test]
        public void ACopiedCategory_GetsItsOwnIdentity()
        {
            var original = ScriptableObject.CreateInstance<VolumeCategory>();
            AssetDatabase.CreateAsset(original, Folder + "/radio.asset");
            var id = original.Id;
            AssetDatabase.SaveAssets();

            AssetDatabase.CopyAsset(Folder + "/radio.asset", Folder + "/copy.asset");
            AssetDatabase.MoveAsset(Folder + "/radio.asset", Folder + "/renamed.asset");

            Assert.AreEqual(id, AssetDatabase.LoadAssetAtPath<VolumeCategory>(Folder + "/renamed.asset").Id);
            Assert.AreNotEqual(id, AssetDatabase.LoadAssetAtPath<VolumeCategory>(Folder + "/copy.asset").Id);
        }

        private static string PresetFolder()
            => AssetDatabase.IsValidFolder("Packages/com.faolline.accessibility/Volumes")
                ? "Packages/com.faolline.accessibility/Volumes"
                : "Assets/FaollineGraphEcosystem/com.faolline.accessibility/Volumes";
    }
}
