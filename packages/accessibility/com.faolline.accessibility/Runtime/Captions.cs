using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// The captions of the sounds heard now. The game signals sounds with <see cref="Play"/> (or a
    /// <see cref="CaptionSource"/> does); a display reads <see cref="Shown"/> (<see cref="CaptionView"/> or yours).
    /// Nothing shows until a category is turned on in <see cref="ReadingSettings"/>.
    /// </summary>
    public sealed class Captions
    {
        private const float BaseReadingSeconds = 1.5f;
        private const float SecondsPerCharacter = 0.05f;
        private const int LineLength = 40;
        private const float BehindAngle = 135f;
        private const float DefaultHalfView = 45f;

        private sealed class Heard
        {
            public CaptionEntry Entry;
            public string Text;
            public Vector3? Position;
            public float Start;
            public float Duration;
            public int Order;
            public float Range;
            public readonly HashSet<object> Looping = new HashSet<object>();
        }

        /// <summary>The captions of the game.</summary>
        public static Captions Current { get; private set; } = new Captions();

        private readonly List<Heard> _heard = new List<Heard>();
        private readonly List<ShownCaption> _shown = new List<ShownCaption>();
        private readonly object _anonymous = new object();
        private float _time;
        private int _order;
        private int _maxShown = 2;

        /// <summary>The translation of a key, in the game's current language. Null: entries show their own text.</summary>
        public Func<string, string> Translate { get; set; }

        /// <summary>Where the player hears from. Null: the main camera.</summary>
        public Transform Listener { get; set; }

        /// <summary>Captions on screen at once: 2 by default, from 1 to 3.</summary>
        public int MaxShown
        {
            get => _maxShown;
            set => _maxShown = Mathf.Clamp(value, 1, 3);
        }

        /// <summary>
        /// Signals a sound. <paramref name="position"/>: where it is in the world, null for music or the interface.
        /// <paramref name="seconds"/>: its length. A <paramref name="looping"/> one is ended with <see cref="Stop"/>,
        /// with the same <paramref name="source"/> when several things play it. Beyond <paramref name="range"/> (or the
        /// entry's, the shorter) it is not told; 0: no limit.
        /// </summary>
        public void Play(CaptionEntry entry, Vector3? position = null, float seconds = 0f, bool looping = false,
            object source = null, float range = 0f)
        {
            if (entry == null) return;
            if (entry.range > 0f && (range <= 0f || entry.range < range)) range = entry.range;
            // A loop is kept even from too far: the listener may come closer.
            if (!looping && TooFar(range, position)) return;
            var text = TextOf(entry);
            float reading = BaseReadingSeconds +
                (SecondsPerCharacter + ReadingSettings.Current.DelayPerCharacter) * text.Length;
            float duration = Mathf.Max(reading, entry.minimumSeconds, looping ? 0f : seconds);

            var heard = _heard.FirstOrDefault(h => h.Entry == entry);
            if (heard == null) _heard.Add(heard = new Heard { Entry = entry });
            // Signalled again while on screen: one caption, kept longer.
            heard.Start = _time;
            heard.Order = ++_order;
            heard.Duration = duration;
            heard.Text = Wrap(text);
            heard.Position = position;
            heard.Range = range;
            if (looping) heard.Looping.Add(source ?? _anonymous);
            CaptionClock.Ensure(this);
        }

        /// <summary>Signals <paramref name="sound"/> if <paramref name="catalogue"/> describes it.</summary>
        public void Play(CaptionCatalogue catalogue, AudioClip sound, Vector3? position = null)
        {
            if (catalogue != null) Play(catalogue.Find(sound), position, sound != null ? sound.length : 0f);
        }

        /// <summary>A looping sound has stopped. Its caption stays long enough to be read.</summary>
        public void Stop(CaptionEntry entry, object source = null)
            => _heard.FirstOrDefault(h => h.Entry == entry)?.Looping.Remove(source ?? _anonymous);

        // A looping sound that moves.
        internal void Move(CaptionEntry entry, Vector3 position)
        {
            var heard = _heard.FirstOrDefault(h => h.Entry == entry);
            if (heard != null) heard.Position = position;
        }

        /// <summary>Forgets every sound, as on leaving a level.</summary>
        public void Clear() => _heard.Clear();

        /// <summary>Lets time pass. Done by the library in play; suspended settings stop it.</summary>
        public void Advance(float seconds)
        {
            if (ReadingSettings.Current.Suspended || seconds <= 0f) return;
            _time += seconds;
            _heard.RemoveAll(h => h.Looping.Count == 0 && _time - h.Start >= h.Duration);
        }

        /// <summary>The captions to show now: the most important first, then the newest.</summary>
        public IReadOnlyList<ShownCaption> Shown
        {
            get
            {
                _shown.Clear();
                var settings = ReadingSettings.Current;
                foreach (var heard in _heard.Where(h => settings.IsCaptioned(h.Entry.category) && Visible(h)
                                                          && (h.Looping.Count == 0 || !TooFar(h.Range, h.Position)))
                             .OrderByDescending(h => h.Entry.importance).ThenByDescending(h => h.Order).Take(_maxShown))
                    _shown.Add(new ShownCaption(heard.Entry, heard.Text, DirectionOf(heard.Position), Remaining(heard)));
                return _shown;
            }
        }

        private bool Stays(Heard heard) => heard.Looping.Count > 0 && heard.Entry.loop == CaptionLoop.Stay;

        private float Age(Heard heard)
        {
            float age = _time - heard.Start;
            return heard.Looping.Count > 0 && heard.Entry.loop == CaptionLoop.Repeat
                ? age % Mathf.Max(1f, heard.Entry.repeatSeconds)
                : age;
        }

        private bool Visible(Heard heard) => Stays(heard) || Age(heard) < heard.Duration;

        private float Remaining(Heard heard)
            => Stays(heard) ? float.PositiveInfinity : heard.Duration - Age(heard);

        private string TextOf(CaptionEntry entry)
        {
            var text = Translate != null && !string.IsNullOrEmpty(entry.textKey) ? Translate(entry.textKey) : entry.text;
            return string.IsNullOrEmpty(text) ? "#" + entry.textKey : text;
        }

        private Transform Ears => Listener != null ? Listener : Camera.main != null ? Camera.main.transform : null;

        private bool TooFar(float range, Vector3? position)
            => range > 0f && position.HasValue && Ears != null
               && Vector3.Distance(Ears.position, position.Value) > range;

        private CaptionDirection DirectionOf(Vector3? position)
        {
            var ears = Ears;
            if (!position.HasValue || ears == null) return CaptionDirection.None;
            var local = Quaternion.Inverse(ears.rotation) * (position.Value - ears.position);
            if (new Vector2(local.x, local.z).sqrMagnitude < 0.0001f) return CaptionDirection.None;
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;

            var camera = ears.GetComponent<Camera>();
            float halfView = camera == null || camera.orthographic
                ? DefaultHalfView
                : Camera.VerticalToHorizontalFieldOfView(camera.fieldOfView, camera.aspect) * 0.5f;
            if (Mathf.Abs(angle) <= halfView) return CaptionDirection.None;
            if (Mathf.Abs(angle) > BehindAngle) return CaptionDirection.Behind;
            return angle > 0f ? CaptionDirection.Right : CaptionDirection.Left;
        }

        internal static int LineCount(string text)
            => string.IsNullOrEmpty(text) ? 0 : Wrap(text).Split('\n').Length;

        // Cuts between words; a word longer than a line keeps a line of its own.
        private static string Wrap(string text)
        {
            var result = new StringBuilder();
            int length = 0;
            foreach (var word in text.Split(' '))
            {
                if (length > 0 && length + 1 + word.Length > LineLength)
                {
                    result.Append('\n');
                    length = 0;
                }
                else if (length > 0)
                {
                    result.Append(' ');
                    length++;
                }
                result.Append(word);
                length += word.Length;
            }
            return result.ToString();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = new Captions();
    }
}
