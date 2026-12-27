using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Tells when localized sounds are all loaded at launch: referenced directly by their tables, with an import that
    /// preloads them. This is what Unity does by default, for every language at once.
    /// </summary>
    public static class LocalizedSoundLoading
    {
        /// <summary>Raised when an import may have changed <see cref="Warning"/>.</summary>
        public static event System.Action Changed;

        internal static void RaiseChanged() => Changed?.Invoke();

        /// <summary>The warning for the project, or null when no sound is loaded at launch.</summary>
        public static string Warning()
        {
            var store = TableStores.Active;
            return store == null ? null : Message(store.DirectlyReferencedSounds());
        }

        internal static string Message(IEnumerable<AudioClip> sounds)
        {
            int count = 0, compressed = 0;
            long bytes = 0;
            foreach (var clip in sounds)
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) is AudioImporter importer)) continue;
                var settings = Settings(importer);
                if (!settings.preloadAudioData || settings.loadType == AudioClipLoadType.Streaming) continue;
                count++;
                if (settings.loadType == AudioClipLoadType.CompressedInMemory) compressed++;
                else bytes += (long)clip.samples * clip.channels * sizeof(short);
            }
            if (count == 0) return null;

            var size = (bytes / 1048576f).ToString("0.0", CultureInfo.InvariantCulture);
            return $"{count} localized sounds are loaded at launch, in every language (Direct References and Preload " +
                   $"Audio Data): about {size} MB of decompressed audio" +
                   (compressed > 0 ? $", plus {compressed} of them kept compressed" : "") +
                   ". Untick Preload Audio Data on them, or use the Addressables content source.";
        }

        private static AudioImporterSampleSettings Settings(AudioImporter importer)
        {
            var platform = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget).ToString();
            return importer.ContainsSampleSettingsOverride(platform)
                ? importer.GetOverrideSampleSettings(platform)
                : importer.defaultSampleSettings;
        }
    }
}
