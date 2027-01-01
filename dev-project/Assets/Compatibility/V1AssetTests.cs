using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.Compatibility
{
    /// <summary>Assets made with v1 open with every node, type and value they were saved with.</summary>
    public sealed class V1AssetTests
    {
        private const string Folder = "Assets/__V1Compatibility";

        public static string Data
            => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "V1Data");

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Folder);

        [Test]
        public void EveryAssetOfV1_KeepsItsTypesAndValues()
        {
            // The data holds made-up values: what components complain about while loading them is not the point.
            LogAssert.ignoreFailingMessages = true;
            AssetDatabase.DeleteAsset(Folder);
            Directory.CreateDirectory(Folder);
            foreach (var file in Directory.GetFiles(Path.Combine(Data, "assets")))
                File.Copy(file, Path.Combine(Folder, Path.GetFileName(file)));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var problems = new List<string>();
            var actual = AssetDump.Folder(Folder, problems);
            var expected = File.ReadAllText(Path.Combine(Data, "assets-expected.txt")).Replace("\r\n", "\n");

            Assert.IsEmpty(problems, string.Join("\n", problems));
            var a = actual.Split('\n');
            var e = expected.Split('\n');
            for (var i = 0; i < System.Math.Min(a.Length, e.Length); i++)
                Assert.AreEqual(e[i], a[i], $"first difference at line {i + 1}");
            Assert.AreEqual(e.Length, a.Length, "values were lost or added");
        }
    }
}
