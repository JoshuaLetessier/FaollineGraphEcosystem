using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// How many dialogues hold each voice, so that one is only unloaded when the last of them is over.
    /// </summary>
    internal static class VoiceUsage
    {
        private static readonly Dictionary<AudioClip, int> Holders = new Dictionary<AudioClip, int>();

        // The counts outlive a play session when the domain is not reloaded.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() => Holders.Clear();

        public static void Hold(AudioClip clip)
        {
            Holders.TryGetValue(clip, out var count);
            Holders[clip] = count + 1;
        }

        /// <summary>Gives back one hold, and unloads the audio data when it was the last.</summary>
        public static void Release(AudioClip clip)
        {
            if (!Holders.TryGetValue(clip, out var count)) return;
            if (count > 1)
            {
                Holders[clip] = count - 1;
                return;
            }
            Holders.Remove(clip);
            if (clip != null) clip.UnloadAudioData();
        }
    }
}
