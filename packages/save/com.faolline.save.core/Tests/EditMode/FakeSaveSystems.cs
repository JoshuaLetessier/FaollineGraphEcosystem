using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Faolline.Save.Tests
{
    // Two distinct in-memory ISaveSystem<T> implementations so tests can register
    // several "backends" on a SaveManager<T> without touching disk or PlayerPrefs.
    // They must be separate types: SaveManager keys registrations by typeof(TSystem).

    internal class FakeSaveSystemA<T> : ISaveSystem<T>
    {
        private readonly Dictionary<string, T> _data = new();

        public void Save(string key, T data) => _data[key] = data;
        public T Load(string key) => _data.TryGetValue(key, out var value) ? value : default;
        public void Delete(string key) => _data.Remove(key);
        public void DeleteAll() => _data.Clear();
        public bool Exists(string key) => _data.ContainsKey(key);
        public IEnumerable<string> GetAllKeys() => _data.Keys;

        public Task SaveAsync(string key, T data, CancellationToken cancellationToken = default)
        {
            Save(key, data);
            return Task.CompletedTask;
        }

        public Task<T> LoadAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(Load(key));
    }

    internal class FakeSaveSystemB<T> : ISaveSystem<T>
    {
        private readonly Dictionary<string, T> _data = new();

        public void Save(string key, T data) => _data[key] = data;
        public T Load(string key) => _data.TryGetValue(key, out var value) ? value : default;
        public void Delete(string key) => _data.Remove(key);
        public void DeleteAll() => _data.Clear();
        public bool Exists(string key) => _data.ContainsKey(key);
        public IEnumerable<string> GetAllKeys() => _data.Keys;

        public Task SaveAsync(string key, T data, CancellationToken cancellationToken = default)
        {
            Save(key, data);
            return Task.CompletedTask;
        }

        public Task<T> LoadAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(Load(key));
    }
}
