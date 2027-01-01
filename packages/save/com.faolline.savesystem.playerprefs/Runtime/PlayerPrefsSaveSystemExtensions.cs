namespace SaveSystem
{
    namespace SSPlayerPrefs
    {
        /// <summary>
        /// Fluent helpers to cut down on SaveManager&lt;T&gt; + Register(...) boilerplate.
        /// </summary>
        public static class PlayerPrefsSaveSystemExtensions
        {
            /// <summary>
            /// Registers a <see cref="PlayerPrefsSaveSystem{T}"/> on this manager and returns it
            /// for chaining, e.g. <c>new SaveManager&lt;T&gt;().WithJson().WithPlayerPrefs()</c>.
            /// </summary>
            public static SaveManager<T> WithPlayerPrefs<T>(this SaveManager<T> manager)
            {
                manager.Register(new PlayerPrefsSaveSystem<T>());
                return manager;
            }
        }
    }
}
