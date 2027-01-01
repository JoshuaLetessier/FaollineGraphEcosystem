using NUnit.Framework;
using UnityEditor;
using Faolline.Graph.Quest.Editor;

namespace Faolline.Graph.Quest.Tests
{
    public sealed class QuestSampleBuilderTests
    {
        private const string SampleFolder = "Assets/GraphQuestSamples";
        private string _createdPath;

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_createdPath)) AssetDatabase.DeleteAsset(_createdPath);
            _createdPath = null;
            if (AssetDatabase.IsValidFolder(SampleFolder) && AssetDatabase.FindAssets("", new[] { SampleFolder }).Length == 0)
                AssetDatabase.DeleteAsset(SampleFolder);
        }

        [Test]
        public void CreateSample_SavesUnderTheProjectsAssets_NotInsideThePackage()
        {
            var quest = QuestSampleBuilder.CreateSample();
            _createdPath = AssetDatabase.GetAssetPath(quest);

            StringAssert.StartsWith(SampleFolder + "/", _createdPath);
        }

        [Test]
        public void CreateSample_EvaluatesWithItsFirstObjectiveActive()
        {
            var quest = QuestSampleBuilder.CreateSample();
            _createdPath = AssetDatabase.GetAssetPath(quest);

            var evaluator = new QuestEvaluator(quest, new QuestContext());
            evaluator.Evaluate();

            Assert.AreEqual(QuestState.Active, evaluator.GetObjectiveState("find_clue"));
            Assert.AreEqual(QuestState.Locked, evaluator.GetObjectiveState("open_door"));
        }
    }
}
