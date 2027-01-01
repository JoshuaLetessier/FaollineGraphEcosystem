using System.Collections;
using Faolline.Accessibility;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    public class AvatarMovementPlayModeTests
    {
        private sealed class View : DialogueViewBase
        {
            public override void ShowLine(LineStep step) { }
            public override void ShowChoices(ChoiceStep step) { }
            public override void HideAll() { }
        }

        private sealed class Counting : AvatarTransition
        {
            public int Spawned;
            public override IEnumerator Spawn(GameObject avatar) { Spawned++; yield break; }
            public override IEnumerator Despawn(GameObject avatar) { yield break; }
            public override IEnumerator DemoteToPrevious(GameObject avatar, Transform parent) { yield break; }
        }

        [TearDown]
        public void TearDown() => ReadingSettings.Current.ResetToDefaults();

        [UnityTest]
        public IEnumerator BackgroundMovementOff_TheAvatarChangesWithoutTransition()
        {
            var go = new GameObject("view");
            var root = new GameObject("current");
            var prefab = new GameObject("avatar");
            var speaker = ScriptableObject.CreateInstance<Speaker>();
            speaker.SpeakerId = "npc";
            speaker.FallbackExpression = prefab;
            var transition = go.AddComponent<Counting>();
            var view = go.AddComponent<View>();
            view.ConfigureAvatarsForTest(root.transform, null);
            view.ConfigureTransitionForTest(transition);
            view.BindSpeakers(new[] { speaker });
            ReadingSettings.Current.BackgroundMovement = false;

            view.TestRequestAvatarSwap("npc", "neutral");
            yield return null;

            Assert.AreEqual(0, transition.Spawned);
            Assert.AreEqual(1, view.TestCurrentAvatarCount);
            Object.Destroy(go);
            Object.Destroy(root);
            Object.Destroy(prefab);
            Object.Destroy(speaker);
        }
    }
}
