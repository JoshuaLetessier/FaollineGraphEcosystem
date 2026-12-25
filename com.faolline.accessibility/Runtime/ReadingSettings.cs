using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// The player's reading preferences, shared by everything on screen. The defaults leave
    /// what the game's author set untouched. The library does not save them: use <see cref="Capture"/> and
    /// <see cref="Apply"/> with the game's own save system.
    /// </summary>
    public sealed class ReadingSettings
    {
        private const float MinTextSpeed = 0.1f;
        private const float MaxTextSpeed = 10f;
        private const float MinTextScale = 0.75f;
        private const float MaxTextScale = 2f;
        private static readonly Regex MarkupTag = new Regex("</?[a-zA-Z#][^<>]*>", RegexOptions.Compiled);

        /// <summary>The settings in effect.</summary>
        public static ReadingSettings Current { get; private set; } = new ReadingSettings();

        private float _textSpeed = 1f;
        private bool _instantText;
        private AutoAdvanceMode _autoAdvance = AutoAdvanceMode.Authored;
        private float _autoAdvanceDelay = -1f;
        private float _delayPerCharacter;
        private float _timeLimitMultiplier = 1f;
        private bool _noTimeLimit;
        private bool _suspended;
        private float _textScale = 1f;
        private float _backgroundOpacity = -1f;

        /// <summary>Raised when a setting actually changes.</summary>
        public event Action Changed;

        /// <summary>Multiplies the text reveal speed. Clamped to 0.1–10.</summary>
        public float TextSpeed
        {
            get => _textSpeed;
            set => Set(ref _textSpeed, float.IsNaN(value) ? 1f : Mathf.Clamp(value, MinTextSpeed, MaxTextSpeed));
        }

        /// <summary>Show lines at once, without the typewriter.</summary>
        public bool InstantText { get => _instantText; set => Set(ref _instantText, value); }

        /// <summary>Whether lines advance by themselves.</summary>
        public AutoAdvanceMode AutoAdvance { get => _autoAdvance; set => Set(ref _autoAdvance, value); }

        /// <summary>Seconds a line stays before auto-advancing; -1 keeps the authored delay.</summary>
        public float AutoAdvanceDelay
        {
            get => _autoAdvanceDelay;
            set => Set(ref _autoAdvanceDelay, value >= 0f ? value : -1f);
        }

        /// <summary>Extra seconds per visible character of the line, added to the delay.</summary>
        public float DelayPerCharacter
        {
            get => _delayPerCharacter;
            set => Set(ref _delayPerCharacter, value > 0f ? value : 0f);
        }

        /// <summary>Multiplies authored time limits (choices, puzzles). At least 1.</summary>
        public float TimeLimitMultiplier
        {
            get => _timeLimitMultiplier;
            set => Set(ref _timeLimitMultiplier, value > 1f ? value : 1f);
        }

        /// <summary>No time limit applies. Wins over <see cref="TimeLimitMultiplier"/>.</summary>
        public bool NoTimeLimit { get => _noTimeLimit; set => Set(ref _noTimeLimit, value); }

        /// <summary>
        /// The game is behind a pause or options screen: timers stand still and dialogue ignores input. Set it
        /// while such a screen is open. Not saved.
        /// </summary>
        public bool Suspended { get => _suspended; set => Set(ref _suspended, value); }

        /// <summary>Multiplies the authored text size. Clamped to 0.75–2.</summary>
        public float TextScale
        {
            get => _textScale;
            set => Set(ref _textScale, float.IsNaN(value) ? 1f : Mathf.Clamp(value, MinTextScale, MaxTextScale));
        }

        /// <summary>Opacity of the background behind the text, 0 to 1; -1 keeps the authored one.</summary>
        public float BackgroundOpacity
        {
            get => _backgroundOpacity;
            set => Set(ref _backgroundOpacity, value >= 0f ? Mathf.Min(value, 1f) : -1f);
        }

        /// <summary>
        /// How long to leave <paramref name="text"/> on screen: <paramref name="baseSeconds"/> (or
        /// <see cref="AutoAdvanceDelay"/> when the player set one), plus <see cref="DelayPerCharacter"/> for each
        /// visible character. Formatting tags are not counted.
        /// </summary>
        public float DisplayTime(string text, float baseSeconds)
        {
            float delay = _autoAdvanceDelay >= 0f ? _autoAdvanceDelay : baseSeconds;
            if (_delayPerCharacter <= 0f) return delay;
            return delay + _delayPerCharacter * MarkupTag.Replace(text ?? string.Empty, string.Empty).Length;
        }

        /// <summary>
        /// The time limit to enforce for an authored one, lengthened by <see cref="TimeLimitMultiplier"/>. False
        /// when there is none: nothing was authored, or the player removed the limits.
        /// </summary>
        public bool TryGetTimeLimit(float authoredSeconds, out float seconds)
        {
            bool limited = authoredSeconds > 0f && !_noTimeLimit;
            seconds = limited ? authoredSeconds * _timeLimitMultiplier : 0f;
            return limited;
        }

        /// <summary>A copy of the saved settings.</summary>
        public ReadingSettingsData Capture() => new ReadingSettingsData
        {
            textSpeed = _textSpeed,
            instantText = _instantText,
            autoAdvance = _autoAdvance,
            autoAdvanceDelay = _autoAdvanceDelay,
            delayPerCharacter = _delayPerCharacter,
            choiceTimeMultiplier = _timeLimitMultiplier,
            noChoiceTimeLimit = _noTimeLimit,
            textScale = _textScale,
            backgroundOpacity = _backgroundOpacity
        };

        /// <summary>Restores settings captured earlier. Does nothing when <paramref name="data"/> is null.</summary>
        public void Apply(ReadingSettingsData data)
        {
            if (data == null) return;
            TextSpeed = data.textSpeed;
            InstantText = data.instantText;
            AutoAdvance = data.autoAdvance;
            AutoAdvanceDelay = data.autoAdvanceDelay;
            DelayPerCharacter = data.delayPerCharacter;
            TimeLimitMultiplier = data.choiceTimeMultiplier;
            NoTimeLimit = data.noChoiceTimeLimit;
            TextScale = data.textScale;
            BackgroundOpacity = data.backgroundOpacity;
        }

        /// <summary>Back to the defaults, timers running.</summary>
        public void ResetToDefaults()
        {
            Apply(new ReadingSettingsData());
            Suspended = false;
        }

        private void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Changed?.Invoke();
        }

        // Play without domain reload would otherwise keep the previous session's values and subscribers.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = new ReadingSettings();
    }
}
