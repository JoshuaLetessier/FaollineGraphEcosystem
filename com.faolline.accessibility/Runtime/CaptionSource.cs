using System;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Put it on an <see cref="AudioSource"/>: what it plays is captioned when the catalogue describes it, with its
    /// side when the sound is spatial. <c>PlayOneShot</c> cannot be seen: signal those with <see cref="Captions.Play(CaptionCatalogue, AudioClip, Vector3?)"/>.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class CaptionSource : MonoBehaviour
    {
        /// <summary>Where the sounds are described.</summary>
        public CaptionCatalogue catalogue;

        private AudioSource _audio;
        private Captions _captions;
        private CaptionEntry _playing;
        private AudioClip _clip;
        private int _sample;

        internal Captions Captions
        {
            get => _captions ?? Faolline.Accessibility.Captions.Current;
            set => _captions = value;
        }

        // AudioSource.isPlaying is not reliable in EditMode.
        internal Func<bool> PlayingForTest { get; set; }

        private void Update() => Check();

        private void OnDisable() => End();

        internal void Check()
        {
            // A sound paused by the game's pause screen has not stopped.
            if (ReadingSettings.Current.Suspended) return;
            if (_audio == null) _audio = GetComponent<AudioSource>();
            bool playing = PlayingForTest != null ? PlayingForTest() : _audio.isPlaying;
            if (!playing)
            {
                End();
                return;
            }

            // Another sound, or the same one started over.
            bool started = _clip != _audio.clip || (!_audio.loop && _audio.timeSamples < _sample);
            _sample = _audio.timeSamples;
            if (!started)
            {
                if (_playing != null && _audio.loop && _audio.spatialBlend > 0f) Captions.Move(_playing, transform.position);
                return;
            }
            End();
            _clip = _audio.clip;
            _playing = catalogue != null ? catalogue.Find(_clip) : null;
            if (_playing == null) return;

            bool spatial = _audio.spatialBlend > 0f;
            // Only a linear rolloff falls silent at its maximum distance.
            float range = spatial && _audio.rolloffMode == AudioRolloffMode.Linear ? _audio.maxDistance : 0f;
            Captions.Play(_playing, spatial ? transform.position : (Vector3?)null,
                _clip.length / Mathf.Max(0.01f, Mathf.Abs(_audio.pitch)), _audio.loop, this, range);
        }

        private void End()
        {
            if (_playing != null) Captions.Stop(_playing, this);
            _playing = null;
            _clip = null;
            _sample = 0;
        }
    }
}
