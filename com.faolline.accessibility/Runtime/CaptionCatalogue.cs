using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>The captions of a game: each sound worth telling is described here once.</summary>
    [CreateAssetMenu(menuName = "Faolline/Accessibility/Caption Catalogue", fileName = "Captions")]
    public sealed class CaptionCatalogue : ScriptableObject
    {
        /// <summary>The entries, the first one winning when a sound is listed twice.</summary>
        public List<CaptionEntry> entries = new List<CaptionEntry>();

        /// <summary>The entry describing <paramref name="sound"/>, or null.</summary>
        public CaptionEntry Find(AudioClip sound)
        {
            if (sound == null) return null;
            foreach (var entry in entries)
                if (entry != null && entry.sounds.Contains(sound)) return entry;
            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var seen = new HashSet<AudioClip>();
            foreach (var entry in entries)
            {
                if (entry == null) continue;
                foreach (var sound in entry.sounds)
                    if (sound != null && !seen.Add(sound))
                        Debug.LogWarning($"[Accessibility] '{sound.name}' is in two captions of '{name}': the first is used.", this);
                if (Captions.LineCount(entry.text) > 2)
                    Debug.LogWarning($"[Accessibility] The caption \"{entry.text}\" of '{name}' needs more than two lines.", this);
            }
        }
#endif
    }
}
