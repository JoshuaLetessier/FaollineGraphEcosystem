using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>Lets time pass for the <see cref="Captions"/> that heard a sound, on a hidden object.</summary>
    [AddComponentMenu("")]
    internal sealed class CaptionClock : MonoBehaviour
    {
        private static CaptionClock _instance;
        private readonly HashSet<Captions> _boards = new HashSet<Captions>();

        // Outside play, tests let time pass by hand.
        internal static void Ensure(Captions captions)
        {
            if (!Application.isPlaying) return;
            if (_instance == null)
            {
                var host = new GameObject("Caption Clock") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(host);
                _instance = host.AddComponent<CaptionClock>();
            }
            _instance._boards.Add(captions);
        }

        private void Update()
        {
            foreach (var captions in _boards) captions.Advance(Time.unscaledDeltaTime);
        }
    }
}
