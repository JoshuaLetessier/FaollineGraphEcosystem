using System;
using System.Collections.Generic;

namespace SaveSystem
{
    /// <summary>
    /// Single entry point aggregating several SaveManager&lt;T&gt; instances, one per data type
    /// (e.g. GameSettings, PlayerProgress, Inventory), instead of each system owning its own
    /// standalone SaveManager&lt;T&gt; with no shared access point.
    /// </summary>
    public class SaveService
    {
        private readonly Dictionary<Type, object> _managers = new();

        /// <summary>
        /// Registers a SaveManager&lt;T&gt; for type T and returns it for chaining.
        /// </summary>
        public SaveManager<T> Register<T>(SaveManager<T> manager)
        {
            _managers[typeof(T)] = manager;
            return manager;
        }

        /// <summary>
        /// Returns the SaveManager&lt;T&gt; registered for T.
        /// </summary>
        /// <exception cref="InvalidOperationException">No manager was registered for T.</exception>
        public SaveManager<T> For<T>()
        {
            if (TryFor<T>(out var manager))
            {
                return manager;
            }
            throw new InvalidOperationException(
                $"No SaveManager<{typeof(T).Name}> registered on this SaveService. Call Register<{typeof(T).Name}>(...) first.");
        }

        /// <summary>
        /// Tries to get the SaveManager&lt;T&gt; registered for T.
        /// </summary>
        public bool TryFor<T>(out SaveManager<T> manager)
        {
            if (_managers.TryGetValue(typeof(T), out var raw))
            {
                manager = (SaveManager<T>)raw;
                return true;
            }
            manager = null;
            return false;
        }

        /// <summary>
        /// Checks whether a SaveManager&lt;T&gt; is registered for T.
        /// </summary>
        public bool IsRegistered<T>()
        {
            return _managers.ContainsKey(typeof(T));
        }

        /// <summary>
        /// Unregisters the SaveManager&lt;T&gt; for T, if any.
        /// </summary>
        public void Unregister<T>()
        {
            _managers.Remove(typeof(T));
        }
    }
}
