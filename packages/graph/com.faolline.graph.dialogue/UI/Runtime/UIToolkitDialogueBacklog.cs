using System.Collections.Generic;
using Faolline.Accessibility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// UI Toolkit line history: one label per line shown, at the player's text size. Bind it to a
    /// <see cref="DialogueDriver"/>, or call <see cref="Add"/> yourself (flow-embedded dialogue). It adds the
    /// labels to an element of your document, a <c>ScrollView</c> for instance, which you style.
    /// </summary>
    public sealed class UIToolkitDialogueBacklog : MonoBehaviour
    {
        [SerializeField] private DialogueDriver driver;
        [SerializeField] private UIDocument document;
        [SerializeField, Tooltip("Element the entries are added to. Show, Hide and Toggle display it.")]
        private string containerName = "dialogue-backlog";
        [SerializeField, Tooltip("USS class of each entry.")]
        private string entryClass = "dialogue-backlog-entry";
        [SerializeField, Tooltip("{0} = speaker name, {1} = line text.")]
        private string entryFormat = "{0}: {1}";

        private readonly List<Label> _entries = new List<Label>();
        private VisualElement _container;
        private ReadingSettings _listened;
        private bool _boundToDriver;

        /// <summary>Number of history entries.</summary>
        public int EntryCount => _entries.Count;

        private VisualElement Container
        {
            get
            {
                // The document rebuilds its tree when re-enabled: an element off its panel is stale.
                if (document != null && (_container == null || _container.panel == null))
                    _container = document.rootVisualElement?.Q<VisualElement>(containerName);
                return _container;
            }
        }

        private void OnEnable() { if (driver != null) Bind(driver); }
        private void OnDisable() => Unbind();

        private void OnDestroy()
        {
            Unbind();
            if (_listened != null) _listened.Changed -= ApplyTextScale;
            _listened = null;
        }

        /// <summary>Follows <paramref name="target"/> and rebuilds the list from its current history.</summary>
        public void Bind(DialogueDriver target)
        {
            Unbind();
            driver = target;
            if (driver == null) return;
            Rebuild();
            driver.OnLineShown += Add;
            _boundToDriver = true;
        }

        private void Unbind()
        {
            if (_boundToDriver && driver != null) driver.OnLineShown -= Add;
            _boundToDriver = false;
        }

        /// <summary>Clears and re-adds every entry from the driver's history.</summary>
        public void Rebuild()
        {
            Clear();
            if (driver == null) return;
            foreach (var line in driver.History) Add(line);
        }

        /// <summary>Adds one line to the history.</summary>
        public void Add(LineStep step)
        {
            if (step == null) return;
            var entry = new Label(string.Format(entryFormat, step.ResolvedSpeakerName, step.ResolvedText));
            entry.style.whiteSpace = WhiteSpace.Normal;
            if (!string.IsNullOrEmpty(entryClass)) entry.AddToClassList(entryClass);
            _entries.Add(entry);
            Container?.Add(entry);
            Listen();
            entry.AddToClassList(ToolkitContrast.TextClass);
            ToolkitTextScale.Apply(entry, ReadingSettings.Current.TextScale);
            ToolkitContrast.Apply(Container, ReadingSettings.Current.HighContrast);
        }

        /// <summary>Removes every entry.</summary>
        public void Clear()
        {
            foreach (var entry in _entries)
            {
                entry.RemoveFromHierarchy();
            }
            _entries.Clear();
        }

        /// <summary>Displays the history.</summary>
        public void Show()
        {
            var container = Container;
            if (container == null) return;
            foreach (var entry in _entries)
                if (entry.parent != container.contentContainer) container.Add(entry);
            container.style.display = DisplayStyle.Flex;
        }

        /// <summary>Hides the history.</summary>
        public void Hide()
        {
            var container = Container;
            if (container != null) container.style.display = DisplayStyle.None;
        }

        /// <summary>Shows a hidden history, hides a shown one.</summary>
        public void Toggle()
        {
            var container = Container;
            if (container == null) return;
            if (container.resolvedStyle.display == DisplayStyle.None || container.style.display == DisplayStyle.None) Show();
            else Hide();
        }

        private void Listen()
        {
            if (_listened == ReadingSettings.Current) return;
            if (_listened != null) _listened.Changed -= ApplyTextScale;
            _listened = ReadingSettings.Current;
            _listened.Changed += ApplyTextScale;
        }

        private void ApplyTextScale()
        {
            // Destroyed without OnDestroy having run (never awakened).
            if (this == null) { _listened.Changed -= ApplyTextScale; return; }
            foreach (var entry in _entries) ToolkitTextScale.Apply(entry, _listened.TextScale);
            ToolkitContrast.Apply(Container, _listened.HighContrast);
        }

        internal void ConfigureForTest(VisualElement container) => _container = container;
    }
}
