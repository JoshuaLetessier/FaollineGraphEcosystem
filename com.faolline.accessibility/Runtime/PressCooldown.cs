using System;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Ignores a press that follows an accepted one within <see cref="ReadingSettings.PressDelay"/>, in real time.
    /// Use one per command.
    /// </summary>
    public sealed class PressCooldown
    {
        private readonly Func<double> _now;
        private double _accepted = double.NegativeInfinity;

        /// <param name="now">The time in seconds; real time when null.</param>
        public PressCooldown(Func<double> now = null) => _now = now ?? (() => Time.unscaledTimeAsDouble);

        /// <summary>Whether this press counts. Call it once per press.</summary>
        public bool Accept()
        {
            var now = _now();
            if (now - _accepted < ReadingSettings.Current.PressDelay) return false;
            _accepted = now;
            return true;
        }
    }
}
