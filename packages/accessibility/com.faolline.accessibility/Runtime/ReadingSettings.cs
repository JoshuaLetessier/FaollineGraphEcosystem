using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// The player's reading, sound and motion preferences, shared by everything in the game. The defaults leave
    /// what the game's author set untouched. The library does not save them: use <see cref="Capture"/> and
    /// <see cref="Apply"/> with the game's own save system.
    /// </summary>
    public sealed class ReadingSettings
    {
        private const float MinTextSpeed = 0.1f;
        private const float MaxTextSpeed = 10f;
        private const float DefaultMinTextScale = 0.75f;
        private const float DefaultMaxTextScale = 2f;
        private const float SmallestTextScale = 0.1f;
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
        private float _pressDelay;
        private float _minTextScale = DefaultMinTextScale;
        private float _maxTextScale = DefaultMaxTextScale;
        private float _backgroundOpacity = -1f;
        private int _highContrast = -1; // -1: never chosen
        private readonly bool[] _captioned = new bool[3];

        private float _masterVolume = 1f;
        private readonly Dictionary<string, float> _volumes = new Dictionary<string, float>();
        private bool _flashes = true;
        private float _cameraEffects = 1f;
        private bool _backgroundMovement = true;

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
        /// The game is behind a pause or options screen: timers, dialogue text and voice stand still, and dialogue ignores input. Set it
        /// while such a screen is open. Not saved.
        /// </summary>
        public bool Suspended { get => _suspended; set => Set(ref _suspended, value); }

        /// <summary>
        /// Multiplies the authored text size, between <see cref="MinTextScale"/> and <see cref="MaxTextScale"/>.
        /// A value beyond them is remembered and applies if the game widens them.
        /// </summary>
        public float TextScale
        {
            get => Mathf.Clamp(_textScale, _minTextScale, _maxTextScale);
            set
            {
                float before = TextScale;
                _textScale = float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Max(SmallestTextScale, value);
                if (TextScale != before) Changed?.Invoke();
            }
        }

        /// <summary>
        /// Smallest text size the game offers, 0.75 by default, from 0.1 to 1. The game's choice, not the player's:
        /// set it at startup; it is neither saved nor reset.
        /// </summary>
        public float MinTextScale
        {
            get => _minTextScale;
            set => SetBound(ref _minTextScale, float.IsNaN(value) ? DefaultMinTextScale
                : Mathf.Clamp(value, SmallestTextScale, 1f));
        }

        /// <summary>
        /// Largest text size the game offers, 2 by default, at least 1. Set it at startup, with layouts that leave
        /// the room.
        /// </summary>
        public float MaxTextScale
        {
            get => _maxTextScale;
            set => SetBound(ref _maxTextScale, float.IsNaN(value) || float.IsInfinity(value) ? DefaultMaxTextScale
                : Mathf.Max(1f, value));
        }

        /// <summary>Opacity of the background behind the text, 0 to 1; -1 keeps the authored one.</summary>
        public float BackgroundOpacity
        {
            get => _backgroundOpacity;
            set => Set(ref _backgroundOpacity, value >= 0f ? Mathf.Min(value, 1f) : -1f);
        }

        /// <summary>
        /// Texts in strongly contrasted colours. Until the player sets it, it follows the system's preference
        /// (<see cref="SystemContrast"/>). The ready-made views honour it; a game's documents get the class
        /// <see cref="ToolkitContrast.OnClass"/>.
        /// </summary>
        public bool HighContrast
        {
            get => _highContrast < 0 ? SystemContrast.Requested : _highContrast == 1;
            set => SetContrast(value ? 1 : 0);
        }

        /// <summary>Forgets the player's choice: <see cref="HighContrast"/> follows the system again.</summary>
        public void FollowSystemContrast() => SetContrast(-1);

        /// <summary>Whether the sounds of <paramref name="category"/> are captioned. Off by default.</summary>
        public bool IsCaptioned(CaptionCategory category) => _captioned[(int)category];

        /// <summary>Turns the captions of <paramref name="category"/> on or off.</summary>
        public void SetCaptioned(CaptionCategory category, bool captioned)
            => Set(ref _captioned[(int)category], captioned);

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

        /// <summary>
        /// Seconds during which a command ignores a new press after one was accepted, for hands that press twice
        /// without meaning to. From 0 (off, the default) to 1; 0.5 is the value to offer.
        /// </summary>
        public float PressDelay
        {
            get => _pressDelay;
            set => Set(ref _pressDelay, float.IsNaN(value) ? 0f : Mathf.Clamp01(value));
        }

        /// <summary>Volume of everything, 0 to 1.</summary>
        public float MasterVolume
        {
            get => _masterVolume;
            set => Set(ref _masterVolume, float.IsNaN(value) ? 1f : Mathf.Clamp01(value));
        }

        /// <summary>The volume chosen for a category, 0 to 1, without the master. 1 when nothing was chosen.</summary>
        public float GetVolume(string categoryId)
            => !string.IsNullOrEmpty(categoryId) && _volumes.TryGetValue(categoryId, out var volume) ? volume : 1f;

        /// <inheritdoc cref="GetVolume(string)"/>
        public float GetVolume(VolumeCategory category) => GetVolume(category != null ? category.Id : null);

        /// <summary>Sets the volume of a category, 0 to 1.</summary>
        public void SetVolume(string categoryId, float volume)
        {
            if (string.IsNullOrEmpty(categoryId)) return;
            volume = float.IsNaN(volume) ? 1f : Mathf.Clamp01(volume);
            if (GetVolume(categoryId) == volume) return;
            if (volume == 1f) _volumes.Remove(categoryId);
            else _volumes[categoryId] = volume;
            Changed?.Invoke();
        }

        /// <inheritdoc cref="SetVolume(string, float)"/>
        public void SetVolume(VolumeCategory category, float volume) => SetVolume(category != null ? category.Id : null, volume);

        /// <summary>
        /// What a sound of the category is multiplied by: master and category. What an audio mixer or another audio
        /// engine reads.
        /// </summary>
        public float VolumeOf(string categoryId) => _masterVolume * GetVolume(categoryId);

        /// <inheritdoc cref="VolumeOf(string)"/>
        public float VolumeOf(VolumeCategory category) => _masterVolume * GetVolume(category);

        /// <summary>
        /// Whether the screen may flash. The game reads it before each flash. Turning them off does not make flashing
        /// content safe: flashes above the published thresholds should be removed.
        /// </summary>
        public bool Flashes { get => _flashes; set => Set(ref _flashes, value); }

        /// <summary>How much camera shake, bobbing and blur the game may apply, 0 to 1.</summary>
        public float CameraEffects
        {
            get => _cameraEffects;
            set => Set(ref _cameraEffects, float.IsNaN(value) ? 1f : Mathf.Clamp01(value));
        }

        /// <summary>Whether backgrounds and decorations may move.</summary>
        public bool BackgroundMovement { get => _backgroundMovement; set => Set(ref _backgroundMovement, value); }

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
            pressDelay = _pressDelay,
            textScale = _textScale, // the player's choice, even beyond the current bounds
            backgroundOpacity = _backgroundOpacity,
            highContrast = _highContrast,
            captionSounds = _captioned[(int)CaptionCategory.Sound],
            captionAmbience = _captioned[(int)CaptionCategory.Ambience],
            captionMusic = _captioned[(int)CaptionCategory.Music],
            masterVolume = _masterVolume,
            volumes = _volumes.Select(v => new VolumeSetting { id = v.Key, volume = v.Value }).ToList(),
            flashes = _flashes,
            cameraEffects = _cameraEffects,
            backgroundMovement = _backgroundMovement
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
            PressDelay = data.pressDelay;
            TextScale = data.textScale;
            BackgroundOpacity = data.backgroundOpacity;
            SetContrast(data.highContrast < 0 ? -1 : Mathf.Min(data.highContrast, 1));
            SetCaptioned(CaptionCategory.Sound, data.captionSounds);
            SetCaptioned(CaptionCategory.Ambience, data.captionAmbience);
            SetCaptioned(CaptionCategory.Music, data.captionMusic);
            MasterVolume = data.masterVolume;
            var saved = data.volumes ?? new List<VolumeSetting>();
            foreach (var id in _volumes.Keys.Except(saved.Select(v => v.id)).ToList()) SetVolume(id, 1f);
            foreach (var setting in saved) SetVolume(setting.id, setting.volume);
            Flashes = data.flashes;
            CameraEffects = data.cameraEffects;
            BackgroundMovement = data.backgroundMovement;
        }

        /// <summary>Back to the defaults, timers running.</summary>
        public void ResetToDefaults()
        {
            Apply(new ReadingSettingsData());
            Suspended = false;
        }

        private void SetContrast(int choice)
        {
            // Choosing what the system already says is a change too: the game saves it.
            if (_highContrast == choice) return;
            _highContrast = choice;
            Changed?.Invoke();
        }

        internal void SystemContrastChanged()
        {
            if (_highContrast < 0) Changed?.Invoke();
        }

        private void SetBound(ref float bound, float value)
        {
            float before = TextScale;
            bound = value;
            if (TextScale != before) Changed?.Invoke();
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
