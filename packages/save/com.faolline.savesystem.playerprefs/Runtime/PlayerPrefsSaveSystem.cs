using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;

namespace SaveSystem
{
    namespace SSPlayerPrefs
    {
        public class PlayerPrefsSaveSystem<T> : ISaveSystem<T>
        {
            // PlayerPrefs a une API plate sans énumération native : on maintient donc
            // notre propre index des clés pour pouvoir implémenter GetAllKeys().
            // Les clés écrites avant l'introduction de cet index n'y apparaîtront pas
            // tant qu'elles n'auront pas été re-sauvegardées.
            private const string IndexKey = "__SaveSystem_PlayerPrefs_Index__";

            public void Save(string key, T data)
            {
                string json = JsonConvert.SerializeObject(data);
                PlayerPrefs.SetString(key, json);
                AddToIndex(key);
                PlayerPrefs.Save();
                SaveSystemLog.Info($"[PlayerPrefs] Sauvegarde : {key} = {json}");
            }

            public T Load(string key)
            {
                if (!PlayerPrefs.HasKey(key))
                {
                    SaveSystemLog.Error($"[PlayerPrefs] Aucune donnée trouvée pour la clé '{key}'");
                    return default;
                }

                string json = PlayerPrefs.GetString(key);
                SaveSystemLog.Info($"[PlayerPrefs] Chargé : {json}");
                return JsonConvert.DeserializeObject<T>(json);
            }

            public void Delete(string key)
            {
                PlayerPrefs.DeleteKey(key);
                RemoveFromIndex(key);
                SaveSystemLog.Info($"[PlayerPrefs] Clé supprimée : {key}");
            }

            public void DeleteAll()
            {
                PlayerPrefs.DeleteAll();
                SaveSystemLog.Info($"[PlayerPrefs] Toutes les clés ont été supprimées");
            }

            public bool Exists(string key)
            {
                return PlayerPrefs.HasKey(key);
            }

            public IEnumerable<string> GetAllKeys()
            {
                return GetIndex();
            }

            // PlayerPrefs has no async I/O API: these complete synchronously and just let
            // callers use a uniform async ISaveSystem<T> surface across backends.
            public Task SaveAsync(string key, T data, CancellationToken cancellationToken = default)
            {
                Save(key, data);
                return Task.CompletedTask;
            }

            public Task<T> LoadAsync(string key, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(Load(key));
            }

            private List<string> GetIndex()
            {
                if (!PlayerPrefs.HasKey(IndexKey))
                    return new List<string>();

                string json = PlayerPrefs.GetString(IndexKey);
                return JsonConvert.DeserializeObject<List<string>>(json) ?? new List<string>();
            }

            private void AddToIndex(string key)
            {
                var index = GetIndex();
                if (!index.Contains(key))
                {
                    index.Add(key);
                    PlayerPrefs.SetString(IndexKey, JsonConvert.SerializeObject(index));
                }
            }

            private void RemoveFromIndex(string key)
            {
                var index = GetIndex();
                if (index.Remove(key))
                {
                    PlayerPrefs.SetString(IndexKey, JsonConvert.SerializeObject(index));
                }
            }
        }
    }
}
