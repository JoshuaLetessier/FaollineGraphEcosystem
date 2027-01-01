using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Plays a clip in the editor, outside Play mode. Unity has this for its own audio inspector but not publicly: when a
    /// Unity version no longer has it, <see cref="IsAvailable"/> is false and play buttons should hide.
    /// </summary>
    public static class AudioPreview
    {
        private static readonly MethodInfo s_play = Find("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool));
        private static readonly MethodInfo s_stop = Find("StopAllPreviewClips");
        private static readonly MethodInfo s_isPlaying = Find("IsPreviewClipPlaying");

        public static bool IsAvailable => s_play != null && s_stop != null;

        /// <summary>The clip of the last <see cref="Play"/> while it is heard, or null.</summary>
        public static AudioClip Playing => s_current != null && IsPlaying ? s_current : null;

        private static AudioClip s_current;
        private static bool IsPlaying => s_isPlaying != null && (bool)s_isPlaying.Invoke(null, null);

        /// <summary>Plays <paramref name="clip"/> from the start, in place of the one being played.</summary>
        public static void Play(AudioClip clip)
        {
            if (!IsAvailable) return;
            Stop();
            if (clip == null) return;
            s_current = clip;
            s_play.Invoke(null, new object[] { clip, 0, false });
        }

        public static void Stop()
        {
            s_current = null;
            s_stop?.Invoke(null, null);
        }

        private static MethodInfo Find(string name, params Type[] parameters)
            => typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil")
                ?.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, parameters, null);
    }
}
