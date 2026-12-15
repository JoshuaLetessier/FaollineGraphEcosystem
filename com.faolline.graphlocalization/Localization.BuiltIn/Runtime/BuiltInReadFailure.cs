using System;
using Faolline.GraphLogging;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>
    /// Reports why Unity refused a read, once per reason: <i>Defer Initialization</i> on and a text asked for before the
    /// game initialized localization, for instance. Unity throws there; a dialogue shows the #key marker instead.
    /// </summary>
    internal static class BuiltInReadFailure
    {
        private static string _last;

        public static void Report(Exception e)
        {
            if (_last == e.Message) return;
            _last = e.Message;
            Logging.Warning("GraphLocalization.Playback", $"Unity localization could not be read: {e.Message}");
        }
    }
}
