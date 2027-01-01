using UnityEngine;
using UnityEngine.Audio;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Put it on a sound source: it plays at its authored level times the player's volume of its category.
    /// <see cref="AudioSource.volume"/> then holds that product. A game may <b>set</b> it to a value of its own: it
    /// becomes the authored level. A fade that <b>reads</b> it must read and write <see cref="Volume"/> instead, or
    /// the player's volume would apply again. With a <see cref="VolumeMixer"/> linking the category, none of this
    /// applies: the source goes to the group and its volume is left alone.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DefaultExecutionOrder(10000)] // after the game's own updates
    public sealed class VolumedSource : MonoBehaviour
    {
        [SerializeField, Tooltip("The volume this sound follows.")]
        private VolumeCategory category;
        [SerializeField, Tooltip("The source concerned. Empty: the first of this object.")]
        private AudioSource source;

        // Quiet enough to be silent. Never exactly nothing: a game writing 0 would then go unseen.
        private const float Silent = 0.0001f;

        // Serialized so that a clone of a playing sound keeps the authored level: its source holds the reduced one.
        [SerializeField, HideInInspector] private string categoryId;
        [SerializeField, HideInInspector] private float authored;
        [SerializeField, HideInInspector] private float written;
        [SerializeField, HideInInspector] private bool applied;
        [SerializeField, HideInInspector] private AudioMixerGroup routed;

        // The last answer of IsUnder: asked every frame, and searching a mixer allocates.
        private AudioMixerGroup _askedGroup, _askedPlayer;
        private bool _under;

        /// <summary>The volume this sound follows.</summary>
        public VolumeCategory Category
        {
            get => category;
            set
            {
                category = value;
                categoryId = null;
                ApplyIfActive();
            }
        }

        /// <summary>The id of the category, also settable without the asset.</summary>
        public string CategoryId
        {
            get => !string.IsNullOrEmpty(categoryId) ? categoryId : category != null ? category.Id : null;
            set
            {
                categoryId = value;
                ApplyIfActive();
            }
        }

        /// <summary>The source concerned.</summary>
        public AudioSource Source
        {
            get
            {
                if (source == null) source = GetComponent<AudioSource>();
                return source;
            }
            set
            {
                if (source == value) return;
                Restore();
                Unroute();
                source = value;
            }
        }

        /// <summary>The level the game authored, before the player's volume.</summary>
        public float Volume
        {
            get => applied ? authored : Source.volume;
            set
            {
                authored = Mathf.Clamp01(value);
                written = Source.volume;
                applied = true;
                if (isActiveAndEnabled)
                {
                    Apply();
                    return;
                }
                // Disabled: the sound plays at the game's level, and is neither lowered nor routed.
                Source.volume = authored;
                applied = false;
            }
        }

        private void OnEnable() => Apply();

        private void LateUpdate() => Apply();

        private void OnDisable()
        {
            Restore();
            Unroute();
        }

        internal void Apply()
        {
            var target = Source;
            if (target == null) return;
            var channel = VolumeMixer.Channel(CategoryId);
            var current = target.outputAudioMixerGroup;
            if (channel != null && CanRoute(current, channel.group))
            {
                // The group carries the player's volume: the source gets the game's level back.
                Restore();
                if (current == null || current == routed || VolumeMixer.IsPlayerGroup(current) && current != channel.group)
                {
                    target.outputAudioMixerGroup = channel.group;
                    routed = channel.group;
                }
                return;
            }
            Unroute();
            // What the source holds is not what was written: the game set it.
            if (!applied || !Mathf.Approximately(target.volume, written)) authored = target.volume;
            target.volume = authored * Mathf.Max(Silent, ReadingSettings.Current.VolumeOf(CategoryId));
            written = target.volume;
            applied = true;
        }

        // A group the game chose is kept: the player's group must be on its way out, or the volume is written instead.
        private bool CanRoute(AudioMixerGroup current, AudioMixerGroup player)
        {
            if (current == null || current == routed || current == player) return true;
            // Another category's group would apply that category's volume: this sound goes to its own.
            if (VolumeMixer.IsPlayerGroup(current)) return true;
            if (current != _askedGroup || player != _askedPlayer)
            {
                _askedGroup = current;
                _askedPlayer = player;
                _under = IsUnder(current, player);
            }
            return _under;
        }

        // Follows a mixer into the group it outputs to.
        private static bool IsUnder(AudioMixerGroup group, AudioMixerGroup player)
        {
            for (int hops = 0; group != null && hops < 8; hops++)
            {
                if (group == player) return true;
                var mixer = group.audioMixer;
                // Groups give no parent, only a search by path: "/Music/" must not match "BattleMusic/".
                if (mixer == player.audioMixer)
                    foreach (var below in mixer.FindMatchingGroups("/" + player.name + "/"))
                        if (below == group) return true;
                group = mixer.outputAudioMixerGroup;
            }
            return false;
        }

        private void Unroute()
        {
            if (routed != null && source != null && source.outputAudioMixerGroup == routed) source.outputAudioMixerGroup = null;
            routed = null;
        }

        private void ApplyIfActive()
        {
            if (isActiveAndEnabled) Apply();
        }

        private void Restore()
        {
            if (applied && source != null && Mathf.Approximately(source.volume, written)) source.volume = authored;
            applied = false;
        }
    }
}
