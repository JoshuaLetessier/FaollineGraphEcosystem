using System;
using Faolline.GraphLogging;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>
    /// Reports why Unity refused a read, once per reason and play session: <i>Defer Initialization</i> on and a text asked for before the
    /// game initialized localization, for instance. Unity throws there; a dialogue shows the #key marker instead.
    /// </summary>
    internal static class BuiltInReadFailure
    {
        public static void Report(Exception e)
            => Logging.WarningOnce("GraphLocalization.Playback", e.Message, $"Unity localization could not be read: {e.Message}");
    }
}
