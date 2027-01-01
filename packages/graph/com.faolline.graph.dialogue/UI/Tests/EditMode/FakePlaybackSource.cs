using System;
using UnityEngine;
using Faolline.Graph.Dialogue;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>Test double: a playback source the test drives by hand.</summary>
    internal sealed class FakePlaybackSource : IDialoguePlaybackSource
    {
        public int AdvanceCount;
        public string Chosen;

        public event Action<LineStep> OnLine;
        public event Action<ChoiceStep> OnChoices;
        public event Action<EndStep> OnEnded;
        public event Action OnStuck;

        public void Advance() => AdvanceCount++;
        public void Choose(string choiceId) => Chosen = choiceId;

        public void Line(string text = "Hello", AudioClip voice = null)
            => OnLine?.Invoke(new LineStep("l", "", "", text, "", voice));

        public void Choices(params ChoiceOption[] options) => OnChoices?.Invoke(new ChoiceStep("c", options));

        public void End() => OnEnded?.Invoke(null);

        public void Stuck() => OnStuck?.Invoke();
    }
}
