using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphDialogue;
using Faolline.GraphLocalization;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>Line audio is resolved by the line key from the localized asset provider (no per-node clip).</summary>
    public class DialogueVoiceTests
    {
        private sealed class FakeAssets : ILocalizedAssetProvider
        {
            public readonly Dictionary<string, Object> Map = new Dictionary<string, Object>();
            public T ResolveAsset<T>(string key) where T : Object
                => Map.TryGetValue(key, out var a) ? a as T : null;
        }

        private sealed class FakeLocaleAssets : ILocalizedAssetProvider, ILocaleScopedLocalizedAssetProvider
        {
            public readonly Dictionary<string, Object> ByLocale = new Dictionary<string, Object>();
            public T ResolveAsset<T>(string key) where T : Object => ResolveAssetInLocale<T>(null, key, "active");
            public T ResolveAssetInLocale<T>(string table, string key, string locale) where T : Object
                => ByLocale.TryGetValue(locale, out var a) ? a as T : null;
        }

        // Start → l → End
        private static DialogueGraph BuildGraph()
        {
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            var s = new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId };
            var l = new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId };
            var e = new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId };
            g.AddNode(s); g.AddNode(l); g.AddNode(e);
            g.EntryNodeId = "s";
            g.AddEdge(new BaseEdgeData { Id = "e1", FromNodeId = "s", ToNodeId = "l", PortName = "out" });
            g.AddEdge(new BaseEdgeData { Id = "e2", FromNodeId = "l", ToNodeId = "e", PortName = "out" });
            return g;
        }

        [Test]
        public void LineStep_ResolvesLocalizedVoiceByKey()
        {
            var clip = AudioClip.Create("loc", 64, 1, 44100, false);
            var g = BuildGraph();
            var assets = new FakeAssets();
            assets.Map["line_l"] = clip; // keyed like the text

            var player = new DialoguePlayer(g, new DialogueContext(),
                new CsvLocalizationProvider("Key,en\nline_l,Hi\n", "en"), null,
                LocalizationStrictMode.Permissive, assets);
            LineStep line = null;
            player.OnLine += s => line = s;
            try
            {
                player.Start();
                Assert.AreSame(clip, line.VoiceClip, "Voice should be resolved by the line key from the asset provider.");
            }
            finally { Object.DestroyImmediate(g); Object.DestroyImmediate(clip); }
        }

        [Test]
        public void Voices_FollowTheirOwnLanguage_FromTheNextLine()
        {
            var active = AudioClip.Create("active", 64, 1, 44100, false);
            var english = AudioClip.Create("english", 64, 1, 44100, false);
            var assets = new FakeLocaleAssets();
            assets.ByLocale["active"] = active;
            assets.ByLocale["en"] = english;
            var line = new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId };
            var before = LocalizationContext.Current;
            try
            {
                LocalizationContext.Current = new LocalizationSettings(new CsvLocalizationProvider("Key,fr\nline_l,Salut\n", "fr"), "fr");
                var presenter = new DialoguePresenter(LocalizationContext.Current.Provider, assets);

                Assert.AreSame(active, presenter.ResolveLine(line, null).VoiceClip);
                LocalizationContext.Current.VoiceLocale = "en";
                var step = presenter.ResolveLine(line, null);
                Assert.AreSame(english, step.VoiceClip);
                Assert.AreEqual("Salut", step.ResolvedText);
            }
            finally
            {
                LocalizationContext.Current = before;
                Object.DestroyImmediate(active);
                Object.DestroyImmediate(english);
            }
        }

        [Test]
        public void LineStep_HasNoVoice_WhenNoAssetProvider()
        {
            var g = BuildGraph();
            var player = new DialoguePlayer(g, new DialogueContext(),
                new CsvLocalizationProvider("Key,en\nline_l,Hi\n", "en"));
            LineStep line = null;
            player.OnLine += s => line = s;
            try
            {
                player.Start();
                Assert.IsNull(line.VoiceClip);
            }
            finally { Object.DestroyImmediate(g); }
        }
    }
}
