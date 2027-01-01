using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Faolline.Save
{
    namespace Json
    {
        public class JsonSaveSystem<T> : ISaveSystem<T>
        {
            // Envelope keys use a double-underscore convention to avoid colliding with a
            // genuine field named "version"/"data"/"metadata" on T (see ToDto/DTO conventions).
            private const string VersionKey = "__version__";
            private const string DataKey = "__data__";
            private const string MetadataKey = "__metadata__";
            private const string ChecksumSeparator = "\n---CHECKSUM---\n";
            private const string ScreenshotExtension = "png";

            private readonly string saveDirectory;
            private readonly int _currentVersion;
            private readonly int _legacyVersion;
            private readonly Dictionary<int, Func<JObject, JObject>> _migrations = new();

            /// <param name="currentVersion">
            /// Schema version written to new saves and expected on load. Bump this whenever T's
            /// shape changes in a way old saves can't be deserialized into directly, and register
            /// a migration for the transition via <see cref="RegisterMigration"/>.
            /// </param>
            /// <param name="legacyVersion">
            /// Version assumed for save files written before versioning existed (no version
            /// envelope present). Defaults to <paramref name="currentVersion"/>, i.e. such files
            /// are treated as already current and loaded as-is with no migration attempted -
            /// this keeps existing saves working with zero configuration. Pass an explicit lower
            /// value (e.g. 0) only if you also register migrations to bring them up to date.
            /// </param>
            /// <param name="saveDirectory">
            /// Folder save files are written to and read from. Defaults to
            /// <c>Application.persistentDataPath + "/Saves/"</c>.
            /// </param>
            public JsonSaveSystem(int currentVersion = 1, int? legacyVersion = null, string saveDirectory = null)
            {
                _currentVersion = currentVersion;
                _legacyVersion = legacyVersion ?? currentVersion;
                this.saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                    ? Application.persistentDataPath + "/Saves/"
                    : saveDirectory;

                if (!Directory.Exists(this.saveDirectory))
                {
                    Directory.CreateDirectory(this.saveDirectory);
                    SaveSystemLog.Info($"Dossier de sauvegarde créé : {this.saveDirectory}");
                }
            }

            /// <summary>
            /// Registers a transform from schema version <paramref name="fromVersion"/> to
            /// <paramref name="fromVersion"/> + 1. On load, migrations are applied in sequence
            /// until the data reaches <see cref="_currentVersion"/>. Only applies to saves whose
            /// data serializes as a JSON object (not an array or primitive).
            /// </summary>
            public void RegisterMigration(int fromVersion, Func<JObject, JObject> migrate)
            {
                _migrations[fromVersion] = migrate;
            }

            public void Save(string key, T data) => Save(key, data, metadata: null, screenshotPng: null);

            /// <summary>
            /// Saves data along with optional slot metadata (date is auto-filled; slot name and
            /// playtime are game-specific and up to the caller) and an optional screenshot,
            /// written as a <c>&lt;key&gt;.png</c> sidecar next to the save file.
            /// </summary>
            public void Save(string key, T data, SaveMetadata metadata, byte[] screenshotPng = null)
            {
                try
                {
                    string path = GetPath(key);
                    File.WriteAllText(path, Serialize(data, metadata));
                    WriteScreenshot(key, screenshotPng);
                    SaveSystemLog.Info($"Fichier sauvegardé : {path}");
                }
                catch (Exception e)
                {
                    SaveSystemLog.Error($"ERREUR lors de la sauvegarde : {e.Message}");
                }
            }

            public Task SaveAsync(string key, T data, CancellationToken cancellationToken = default)
                => SaveAsync(key, data, metadata: null, screenshotPng: null, cancellationToken);

            /// <summary>Asynchronous equivalent of <see cref="Save(string, T, SaveMetadata, byte[])"/>.</summary>
            public async Task SaveAsync(string key, T data, SaveMetadata metadata, byte[] screenshotPng, CancellationToken cancellationToken = default)
            {
                try
                {
                    string path = GetPath(key);
                    await File.WriteAllTextAsync(path, Serialize(data, metadata), cancellationToken);

                    if (screenshotPng != null)
                    {
                        await File.WriteAllBytesAsync(GetPath(key, ScreenshotExtension), screenshotPng, cancellationToken);
                    }

                    SaveSystemLog.Info($"Fichier sauvegardé : {path}");
                }
                catch (Exception e)
                {
                    SaveSystemLog.Error($"ERREUR lors de la sauvegarde : {e.Message}");
                }
            }

            public T Load(string key)
            {
                string path;
                try
                {
                    path = GetPath(key);
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
                }

                if (!File.Exists(path))
                {
                    SaveSystemLog.Error($"Fichier introuvable : {path}");
                    return default;
                }

                try
                {
                    string fullContent = File.ReadAllText(path);
                    TryDeserialize(fullContent, out T data);
                    return data;
                }
                catch (Exception e)
                {
                    SaveSystemLog.Error($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
                }
            }

            public async Task<T> LoadAsync(string key, CancellationToken cancellationToken = default)
            {
                string path;
                try
                {
                    path = GetPath(key);
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
                }

                if (!File.Exists(path))
                {
                    SaveSystemLog.Error($"Fichier introuvable : {path}");
                    return default;
                }

                try
                {
                    string fullContent = await File.ReadAllTextAsync(path, cancellationToken);
                    TryDeserialize(fullContent, out T data);
                    return data;
                }
                catch (Exception e)
                {
                    SaveSystemLog.Error($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
                }
            }

            /// <summary>
            /// Reads a save slot's metadata (if any was written) without deserializing the full
            /// T payload - cheap enough to call for every entry in a "Load Game" menu. Returns
            /// null if the slot doesn't exist, is corrupted, or was saved without metadata.
            /// </summary>
            public SaveMetadata GetMetadata(string key)
            {
                string path;
                try
                {
                    path = GetPath(key);
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR : {e.Message}");
                    return null;
                }

                if (!File.Exists(path))
                {
                    return null;
                }

                try
                {
                    string fullContent = File.ReadAllText(path);
                    if (!TryParseEnvelope(fullContent, out JToken root))
                    {
                        return null;
                    }

                    if (root is JObject rootObject && rootObject.TryGetValue(MetadataKey, out JToken metadataToken))
                    {
                        return metadataToken.ToObject<SaveMetadata>();
                    }

                    return null;
                }
                catch (Exception e)
                {
                    SaveSystemLog.Error($"ERREUR lors de la lecture des métadonnées : {e.Message}");
                    return null;
                }
            }

            /// <summary>
            /// Reads the screenshot sidecar for a slot, if one was saved. Returns null if there
            /// isn't one.
            /// </summary>
            public byte[] GetScreenshot(string key)
            {
                string path;
                try
                {
                    path = GetPath(key, ScreenshotExtension);
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR : {e.Message}");
                    return null;
                }

                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }

            /// <summary>
            /// Convenience for populating a "Load Game" menu: every existing key paired with its
            /// metadata (null if that slot has none).
            /// </summary>
            public IEnumerable<(string Key, SaveMetadata Metadata)> GetAllKeysWithMetadata()
            {
                foreach (string key in GetAllKeys())
                {
                    yield return (key, GetMetadata(key));
                }
            }

            public void Delete(string key)
            {
                string path;
                try
                {
                    path = GetPath(key);
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR lors de la suppression : {e.Message}");
                    return;
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                    SaveSystemLog.Info($"Fichier supprimé : {path}");
                }

                string screenshotPath = GetPath(key, ScreenshotExtension);
                if (File.Exists(screenshotPath))
                {
                    File.Delete(screenshotPath);
                }
            }

            public void DeleteAll()
            {
                // On ne supprime que les fichiers de sauvegarde (*.json) créés par ce système,
                // pour éviter d'effacer un fichier tiers qui vivrait dans le même dossier -
                // et leur éventuel sidecar *.png de screenshot du même nom.
                foreach (string file in Directory.GetFiles(saveDirectory, "*.json"))
                {
                    File.Delete(file);

                    string screenshotPath = Path.ChangeExtension(file, ScreenshotExtension);
                    if (File.Exists(screenshotPath))
                    {
                        File.Delete(screenshotPath);
                    }
                }
                SaveSystemLog.Info("Tous les fichiers ont été supprimés.");
            }

            public bool Exists(string key)
            {
                try
                {
                    return File.Exists(GetPath(key));
                }
                catch (ArgumentException e)
                {
                    SaveSystemLog.Error($"ERREUR : {e.Message}");
                    return false;
                }
            }

            public IEnumerable<string> GetAllKeys()
            {
                return Directory.GetFiles(saveDirectory, "*.json")
                    .Select(Path.GetFileNameWithoutExtension);
            }

            // Wraps T in a { __version__, __data__, __metadata__? } envelope so schema
            // migrations have somewhere to read the version from, then appends the integrity
            // checksum.
            // NOTE: the checksum is a SHA-256 of the plain envelope content with no secret
            // key involved. It catches accidental corruption (disk errors, truncated writes,
            // interrupted copies) - it is NOT an anti-cheat measure. Anyone can recompute a
            // valid checksum for hand-edited save data; use a proper encryption/signing
            // module (see roadmap) if you need to guard against player tampering.
            private string Serialize(T data, SaveMetadata metadata)
            {
                var envelope = new JObject
                {
                    [VersionKey] = _currentVersion,
                    [DataKey] = data == null ? JValue.CreateNull() : JToken.FromObject(data)
                };

                if (metadata != null)
                {
                    envelope[MetadataKey] = JToken.FromObject(metadata);
                }

                string json = envelope.ToString(Formatting.Indented);
                string checksum = ComputeHash(json);
                return json + ChecksumSeparator + checksum;
            }

            private void WriteScreenshot(string key, byte[] screenshotPng)
            {
                if (screenshotPng != null)
                {
                    File.WriteAllBytes(GetPath(key, ScreenshotExtension), screenshotPng);
                }
            }

            // Splits off and verifies the checksum, then parses the remaining JSON. Shared by
            // TryDeserialize (full T payload) and GetMetadata (just the __metadata__ token) so
            // listing saves for a menu doesn't require paying for a full T deserialization.
            private bool TryParseEnvelope(string fullContent, out JToken root)
            {
                root = null;

                string[] parts = fullContent.Split(new[] { ChecksumSeparator }, StringSplitOptions.None);
                if (parts.Length != 2)
                {
                    SaveSystemLog.Error("Fichier corrompu ou format invalide !");
                    return false;
                }

                string json = parts[0];
                string savedChecksum = parts[1];

                if (ComputeHash(json) != savedChecksum)
                {
                    SaveSystemLog.Error("Données corrompues !");
                    return false;
                }

                root = JToken.Parse(json);
                return true;
            }

            private bool TryDeserialize(string fullContent, out T data)
            {
                data = default;

                if (!TryParseEnvelope(fullContent, out JToken root))
                {
                    return false;
                }

                int version;
                JToken dataToken;
                if (root is JObject rootObject && rootObject.ContainsKey(VersionKey) && rootObject.ContainsKey(DataKey))
                {
                    version = rootObject[VersionKey]!.Value<int>();
                    dataToken = rootObject[DataKey];
                }
                else
                {
                    // Save written before versioning existed: no envelope, the root IS the data.
                    version = _legacyVersion;
                    dataToken = root;
                }

                for (int v = version; v < _currentVersion; v++)
                {
                    if (dataToken is not JObject dataObject)
                    {
                        SaveSystemLog.Error($"Impossible de migrer : les données à la version {v} ne sont pas un objet JSON.");
                        return false;
                    }

                    if (!_migrations.TryGetValue(v, out var migrate))
                    {
                        SaveSystemLog.Error($"Aucune migration enregistrée de la version {v} vers {v + 1}.");
                        return false;
                    }

                    dataToken = migrate(dataObject);
                }

                data = dataToken.ToObject<T>();
                return true;
            }

            private string GetPath(string key, string extension = "json")
            {
                if (string.IsNullOrWhiteSpace(key))
                    throw new ArgumentException("La clé de sauvegarde ne peut pas être vide.", nameof(key));

                // 🔹 On interdit tout séparateur de chemin ou caractère invalide pour empêcher
                // une clé du type "../../secret" de sortir du dossier de sauvegarde prévu.
                string safeKey = Path.GetFileName(key);
                if (safeKey != key || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new ArgumentException($"Clé de sauvegarde invalide : {key}", nameof(key));

                string fullSaveDirectory = Path.GetFullPath(saveDirectory);
                string fullPath = Path.GetFullPath(Path.Combine(fullSaveDirectory, $"{safeKey}.{extension}"));

                if (!fullPath.StartsWith(fullSaveDirectory, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException($"Clé de sauvegarde invalide : {key}", nameof(key));

                return fullPath;
            }

            private string ComputeHash(string data)
            {
                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
                    return Convert.ToBase64String(hashBytes);
                }
            }
        }
    }
}
