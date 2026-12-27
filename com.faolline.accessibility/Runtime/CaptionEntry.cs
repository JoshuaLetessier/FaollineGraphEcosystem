using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>One sound worth telling: what it is, what to write, and how long.</summary>
    [Serializable]
    public sealed class CaptionEntry
    {
        /// <summary>The sounds this entry describes.</summary>
        public List<AudioClip> sounds = new List<AudioClip>();

        /// <summary>Key given to <see cref="Captions.Translate"/>. Empty: <see cref="text"/> is shown as it is.</summary>
        public string textKey;

        /// <summary>The text when the game does not translate, such as "[A door slams]".</summary>
        public string text;

        /// <summary>What the player turns on or off.</summary>
        public CaptionCategory category;

        /// <summary>The higher, the sooner it is kept when too many sounds play at once.</summary>
        public int importance;

        /// <summary>Seconds the caption stays at least.</summary>
        [Min(0f)] public float minimumSeconds;

        /// <summary>What the caption does while a looping sound plays.</summary>
        public CaptionLoop loop;

        /// <summary>Seconds between two showings of a repeated caption.</summary>
        [Min(1f)] public float repeatSeconds = 10f;

        /// <summary>Beyond this distance the sound is not heard, so not told. 0: no limit.</summary>
        [Min(0f)] public float range;
    }
}
