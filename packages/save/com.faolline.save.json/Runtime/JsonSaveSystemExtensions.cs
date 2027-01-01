namespace Faolline.Save
{
    namespace Json
    {
        /// <summary>
        /// Fluent helpers to cut down on SaveManager&lt;T&gt; + Register(...) boilerplate.
        /// </summary>
        public static class JsonSaveSystemExtensions
        {
            /// <summary>
            /// Registers a <see cref="JsonSaveSystem{T}"/> on this manager and returns it for
            /// chaining, e.g. <c>new SaveManager&lt;T&gt;().WithJson().WithPlayerPrefs()</c>.
            /// </summary>
            public static SaveManager<T> WithJson<T>(this SaveManager<T> manager, int currentVersion = 1, int? legacyVersion = null)
            {
                manager.Register(new JsonSaveSystem<T>(currentVersion, legacyVersion));
                return manager;
            }
        }
    }
}
