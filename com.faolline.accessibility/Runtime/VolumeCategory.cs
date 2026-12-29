using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// A kind of sound with its own volume: music, speech, or one of the game's. Its <see cref="Id"/> is what a save
    /// keeps, so the asset can be renamed and moved.
    /// </summary>
    [CreateAssetMenu(menuName = "Faolline/Accessibility/Volume Category", fileName = "Volume")]
    public sealed class VolumeCategory : ScriptableObject
    {
        /// <summary>The id of the ready-made speech category, which dialogue voices follow.</summary>
        public const string SpeechId = "faolline.speech";

        [SerializeField] private string id = string.Empty;
        // The GUID of the asset the id was made for: a copy of the asset has another one, and gets its own id.
        [SerializeField, HideInInspector] private string owner = string.Empty;
        [SerializeField, Tooltip("Name shown to the player. Empty: the asset's name. The game translates it.")]
        private string displayName = string.Empty;

        /// <summary>What identifies the category.</summary>
        public string Id
        {
            get
            {
                if (string.IsNullOrEmpty(id)) id = System.Guid.NewGuid().ToString("N");
                return id;
            }
        }

        /// <summary>The name to show.</summary>
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;

#if UNITY_EDITOR
        /// <summary>Gives the asset of GUID <paramref name="assetGuid"/> its own id. True when something changed.</summary>
        internal bool Claim(string assetGuid)
        {
            if (owner == assetGuid && !string.IsNullOrEmpty(id)) return false;
            // A new asset keeps the id it may already have handed out; a copy does not.
            if (!string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(id)) id = System.Guid.NewGuid().ToString("N");
            owner = assetGuid;
            return true;
        }
#endif
    }
}
