using System;
using System.Linq;
using UnityEditor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>Raises <see cref="LocalizedSoundLoading.Changed"/> when a sound or a table is imported.</summary>
    internal sealed class LocalizedSoundImportWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Concat(deleted).Any(Matters)) LocalizedSoundLoading.RaiseChanged();
        }

        private static readonly string[] Extensions = { ".asset", ".wav", ".mp3", ".ogg", ".aif", ".aiff", ".flac" };

        // By name: a deleted file has no importer left to ask.
        private static bool Matters(string path)
            => Extensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }
}
