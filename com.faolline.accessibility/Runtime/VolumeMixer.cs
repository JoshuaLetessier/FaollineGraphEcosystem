using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Put one in the first scene to carry the player's volumes on mixer groups: the sounds of a linked category go to
    /// its group and <see cref="AudioSource.volume"/> stays the game's alone, so any fade works.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class VolumeMixer : MonoBehaviour
    {
        private const float SilentDecibels = -80f;

        private static readonly List<VolumeMixer> Active = new List<VolumeMixer>();

        /// <summary>Which group carries each category.</summary>
        public VolumeMixerMap map;

        [SerializeField, Tooltip("Keep this object when another scene is loaded.")]
        private bool keepAcrossScenes = true;

        private ReadingSettings _listened;
        private bool _started;

        /// <summary>The channel of a category in the mixers in use, or null.</summary>
        internal static VolumeMixerChannel Channel(string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId)) return null;
            foreach (var mixer in Active)
            {
                // Not before Start: the group would not hold the player's volume yet.
                if (!mixer._started || mixer.map == null) continue;
                foreach (var channel in mixer.map.channels)
                    if (IsUsable(channel) && channel.category.Id == categoryId
                        && channel.group.audioMixer.GetFloat(channel.parameter, out _)) // exposed, or nothing drives the group
                        return channel;
            }
            return null;
        }

        /// <summary>Whether a group carries the player's volume in the mixers in use.</summary>
        internal static bool IsPlayerGroup(AudioMixerGroup group)
        {
            foreach (var mixer in Active)
            {
                if (mixer.map == null) continue;
                foreach (var channel in mixer.map.channels)
                    if (IsUsable(channel) && channel.group == group) return true;
            }
            return false;
        }

        private static bool IsUsable(VolumeMixerChannel channel)
            => channel != null && channel.group != null && channel.category != null;

        private void OnEnable()
        {
            Active.Add(this);
            _listened = ReadingSettings.Current;
            _listened.Changed += Push;
            if (_started) Push();
        }

        // Not in Awake or OnEnable: Unity ignores a mixer value set that early.
        private void Start()
        {
            if (keepAcrossScenes)
            {
                // Coming back to the first scene must not pile up one mixer per visit.
                foreach (var other in Active)
                    if (other != this && other._started && other.keepAcrossScenes && other.map == map)
                    {
                        Destroy(this);
                        return;
                    }
                if (Application.isPlaying && transform.parent == null) DontDestroyOnLoad(gameObject);
            }
            _started = true;
            Push();
        }

        private void OnDisable()
        {
            Active.Remove(this);
            if (_listened != null) _listened.Changed -= Push;
            _listened = null;
            if (!_started) return;
            // A group left lowered would lower again a sound whose volume is written in its source.
            SetAll(_ => 1f);
            foreach (var other in Active)
                if (other._started) other.Push();
        }

        private void Push() => SetAll(category => ReadingSettings.Current.VolumeOf(category));

        private void SetAll(Func<VolumeCategory, float> volumeOf)
        {
            if (map == null) return;
            foreach (var channel in map.channels)
            {
                if (!IsUsable(channel)) continue;
                float volume = volumeOf(channel.category);
                float decibels = volume > 0.0001f ? 20f * Mathf.Log10(volume) : SilentDecibels;
                if (!channel.group.audioMixer.SetFloat(channel.parameter, decibels))
                    Debug.LogWarning($"[Accessibility] '{channel.group.audioMixer.name}' exposes no parameter '{channel.parameter}'.", this);
            }
        }

        // Play without domain reload would otherwise keep the previous session's mixers.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Active.Clear();
    }
}
