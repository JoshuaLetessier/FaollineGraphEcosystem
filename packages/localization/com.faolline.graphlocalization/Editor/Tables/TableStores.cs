using System;
using System.Collections.Generic;
using UnityEditor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// The Unity localization systems this project can use, found through <see cref="TypeCache"/>: each lives in a
    /// sub-assembly compiled only when its system is present, so this assembly depends on neither.
    /// </summary>
    internal static class TableStores
    {
        private static List<ITableStore> _all;

        public static IReadOnlyList<ITableStore> All
        {
            get
            {
                if (_all != null) return _all;
                _all = new List<ITableStore>();
                foreach (var type in TypeCache.GetTypesDerivedFrom<ITableStore>())
                    if (!type.IsAbstract && !type.IsInterface && type.GetConstructor(Type.EmptyTypes) != null)
                        _all.Add((ITableStore)Activator.CreateInstance(type));
                return _all;
            }
        }

        /// <summary>The system holding the project's tables, or null when the project has none.</summary>
        public static ITableStore Active => Pick(All);

        /// <summary>The system in use, in words for the settings inspector and the dashboard.</summary>
        public static string ActiveLabel
        {
            get
            {
                var active = Active;
                if (active == null) return "none — install com.unity.localization, or use Unity 6.7 or later";
                return active.Backend == UnityLocalizationBackend.BuiltIn ? "Unity's built-in localization" : "com.unity.localization";
            }
        }

        public static ITableStore Find(UnityLocalizationBackend backend) => Find(All, backend);

        /// <summary>
        /// The package while the project still uses it; otherwise the built-in system when this Unity has one —
        /// also when neither is set up yet, since that is the one Unity's settings page then shows.
        /// </summary>
        internal static ITableStore Pick(IReadOnlyList<ITableStore> stores)
        {
            var package = Find(stores, UnityLocalizationBackend.Package);
            if (package != null && package.IsInUse) return package;
            return Find(stores, UnityLocalizationBackend.BuiltIn) ?? package;
        }

        private static ITableStore Find(IReadOnlyList<ITableStore> stores, UnityLocalizationBackend backend)
        {
            foreach (var store in stores)
                if (store.Backend == backend) return store;
            return null;
        }
    }
}
