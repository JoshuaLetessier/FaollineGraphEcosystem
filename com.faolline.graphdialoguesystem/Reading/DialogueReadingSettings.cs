using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faolline.GraphDialogue.Reading
{
    /// <summary>
    /// The player's reading preferences, shared by every dialogue of the running game. The defaults leave
    /// what the game's author set untouched. The library does not save them: use <see cref="Capture"/> and
    /// <see cref="Apply"/> with the game's own save system.
    /// </summary>
    public sealed class DialogueReadingSettings
    {
        private const float MinTextSpeed = 0.1f;
        private const float MaxTextSpeed = 10f;

        /// <summary>The settings in effect.</summary>
        public static DialogueReadingSettings Current { get; private set; } = new DialogueReadingSettings();

        private float _textSpeed = 1f;
        private bool _instantText;
        private AutoAdvanceMode _autoAdvance = AutoAdvanceMode.Authored;
        private float _autoAdvanceDelay = -1f;
        private float _delayPerCharacter;
        private float _choiceTimeMultiplier = 1f;
        private bool _noChoiceTimeLimit;
        private bool _timersSuspended;

        /// <summary>Raised when a setting actually changes.</summary>
        public event Action Changed;

        /// <summary>Multiplies the view's characters per second. Clamped to 0.1–10.</summary>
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

        /// <summary>Multiplies the authored choice time limit. At least 1.</summary>
        public float ChoiceTimeMultiplier
        {
            get => _choiceTimeMultiplier;
            set => Set(ref _choiceTimeMultiplier, value > 1f ? value : 1f);
        }

        /// <summary>No option is ever picked for the player. Wins over <see cref="ChoiceTimeMultiplier"/>.</summary>
        public bool NoChoiceTimeLimit { get => _noChoiceTimeLimit; set => Set(ref _noChoiceTimeLimit, value); }

        /// <summary>
        /// Freezes reading and choice timers, and the built-in dialogue controls: set it while a pause or
        /// options screen is open. Not saved.
        /// </summary>
        public bool TimersSuspended { get => _timersSuspended; set => Set(ref _timersSuspended, value); }

        /// <summary>A copy of the saved settings.</summary>
        public ReadingSettingsData Capture() => new ReadingSettingsData
        {
            textSpeed = _textSpeed,
            instantText = _instantText,
            autoAdvance = _autoAdvance,
            autoAdvanceDelay = _autoAdvanceDelay,
            delayPerCharacter = _delayPerCharacter,
            choiceTimeMultiplier = _choiceTimeMultiplier,
            noChoiceTimeLimit = _noChoiceTimeLimit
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
            ChoiceTimeMultiplier = data.choiceTimeMultiplier;
            NoChoiceTimeLimit = data.noChoiceTimeLimit;
        }

        /// <summary>Back to the defaults, timers running.</summary>
        public void ResetToDefaults()
        {
            Apply(new ReadingSettingsData());
            TimersSuspended = false;
        }

        private void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Changed?.Invoke();
        }

        // Play without domain reload would otherwise keep the previous session's values and subscribers.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = new DialogueReadingSettings();
    }
}
