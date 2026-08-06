using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace SaveSystem
{
    namespace SSJson
    {
        public class JsonSaveSystem<T> : ISaveSystem<T>
        {
            private readonly string saveDirectory = Application.persistentDataPath + "/Saves/";

            public JsonSaveSystem()
            {
                if (!Directory.Exists(saveDirectory))
                {
                    Directory.CreateDirectory(saveDirectory);
                    Debug.Log($"Dossier de sauvegarde créé : {saveDirectory}");
                }
            }

            public void Save(string key, T data)
            {
                try
                {
                    string path = GetPath(key);
                    string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                    string checksum = ComputeHash(json);

                    // 🔹 On sépare proprement les données du checksum
                    string fullContent = json + "\n---CHECKSUM---\n" + checksum;

                    File.WriteAllText(path, fullContent);
                    Debug.Log($"Fichier sauvegardé : {path}");
                }
                catch (Exception e)
                {
                    Debug.LogError($"ERREUR lors de la sauvegarde : {e.Message}");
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
                    Debug.LogError($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
                }

                if (!File.Exists(path))
                {
                    Debug.LogError($"Fichier introuvable : {path}");
                    return default;
                }

                try
                {
                    // 🔹 Lire tout le fichier
                    string fullContent = File.ReadAllText(path);

                    // 🔹 Séparer JSON et Checksum
                    string[] parts = fullContent.Split(new string[] { "\n---CHECKSUM---\n" }, StringSplitOptions.None);
                    if (parts.Length != 2)
                    {
                        Debug.LogError("Fichier corrompu ou format invalide !");
                        return default;
                    }

                    string json = parts[0];
                    string savedChecksum = parts[1];

                    // 🔹 Vérifier l'intégrité des données
                    if (ComputeHash(json) != savedChecksum)
                    {
                        Debug.LogError("Données corrompues !");
                        return default;
                    }

                    return JsonConvert.DeserializeObject<T>(json);
                }
                catch (Exception e)
                {
                    Debug.LogError($"ERREUR lors du chargement du fichier : {e.Message}");
                    return default;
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
                    Debug.LogError($"ERREUR lors de la suppression : {e.Message}");
                    return;
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                    Debug.Log($"Fichier supprimé : {path}");
                }
            }

            public void DeleteAll()
            {
                // On ne supprime que les fichiers de sauvegarde (*.json) créés par ce système,
                // pour éviter d'effacer un fichier tiers qui vivrait dans le même dossier.
                foreach (string file in Directory.GetFiles(saveDirectory, "*.json"))
                {
                    File.Delete(file);
                }
                Debug.Log("Tous les fichiers ont été supprimés.");
            }

            public bool Exists(string key)
            {
                try
                {
                    return File.Exists(GetPath(key));
                }
                catch (ArgumentException e)
                {
                    Debug.LogError($"ERREUR : {e.Message}");
                    return false;
                }
            }

            public IEnumerable<string> GetAllKeys()
            {
                return Directory.GetFiles(saveDirectory, "*.json")
                    .Select(Path.GetFileNameWithoutExtension);
            }

            private string GetPath(string key)
            {
                if (string.IsNullOrWhiteSpace(key))
                    throw new ArgumentException("La clé de sauvegarde ne peut pas être vide.", nameof(key));

                // 🔹 On interdit tout séparateur de chemin ou caractère invalide pour empêcher
                // une clé du type "../../secret" de sortir du dossier de sauvegarde prévu.
                string safeKey = Path.GetFileName(key);
                if (safeKey != key || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new ArgumentException($"Clé de sauvegarde invalide : {key}", nameof(key));

                string fullSaveDirectory = Path.GetFullPath(saveDirectory);
                string fullPath = Path.GetFullPath(Path.Combine(fullSaveDirectory, $"{safeKey}.json"));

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
