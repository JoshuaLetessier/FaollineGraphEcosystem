using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Faolline.Save
{
    public interface ISaveSystem<T>
    {
        void Save(string key, T data);
        T Load(string key);
        void Delete(string key);
        void DeleteAll();
        bool Exists(string key);

        /// <summary>
        /// Returns the keys of all save slots currently present in this backend.
        /// </summary>
        IEnumerable<string> GetAllKeys();

        /// <summary>
        /// Asynchronous equivalent of <see cref="Save"/>. Backed by real async I/O where the
        /// underlying storage supports it (e.g. file writes); backends without native async
        /// I/O (e.g. PlayerPrefs) complete synchronously and return an already-finished Task.
        /// </summary>
        Task SaveAsync(string key, T data, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronous equivalent of <see cref="Load"/>. See <see cref="SaveAsync"/> for the
        /// synchronous-backend caveat.
        /// </summary>
        Task<T> LoadAsync(string key, CancellationToken cancellationToken = default);
    }
}
