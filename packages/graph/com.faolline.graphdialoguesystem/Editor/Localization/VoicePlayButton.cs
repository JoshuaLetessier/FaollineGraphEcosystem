using System;
using Faolline.GraphLocalization.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Plays a voice in the editor; stops it while it is heard. Hidden when Unity cannot, disabled without a voice.</summary>
    internal sealed class VoicePlayButton : Button
    {
        private readonly Func<AudioClip> _clip;

        public VoicePlayButton(Func<AudioClip> clip)
        {
            _clip = clip;
            name = "line-voice-play";
            style.width = 24f;
            style.display = AudioPreview.IsAvailable ? DisplayStyle.Flex : DisplayStyle.None;
            clicked += Toggle;
            schedule.Execute(Refresh).Every(250);
            Refresh();
        }

        private bool IsPlaying => _clip() is { } clip && clip != null && AudioPreview.Playing == clip;

        private void Toggle()
        {
            if (IsPlaying) AudioPreview.Stop();
            else AudioPreview.Play(_clip());
            Refresh();
        }

        public void Refresh()
        {
            SetEnabled(_clip() != null);
            text = IsPlaying ? "■" : "▶";
            tooltip = IsPlaying ? "Stop" : "Listen";
        }
    }
}
