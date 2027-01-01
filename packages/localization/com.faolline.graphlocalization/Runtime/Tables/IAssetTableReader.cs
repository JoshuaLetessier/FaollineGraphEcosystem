namespace Faolline.GraphLocalization
{
    /// <summary>
    /// The one place a lookup opens an asset collection of one of Unity's localization systems. Also lets tests observe
    /// which collections a lookup opened.
    /// </summary>
    internal interface IAssetTableReader
    {
        /// <summary>
        /// True when <paramref name="collection"/> defines <paramref name="key"/>; <paramref name="asset"/> may be
        /// null when the key exists but is unassigned for <paramref name="locale"/> (null: the active locale).
        /// </summary>
        bool TryRead<T>(string collection, string key, string locale, out T asset) where T : UnityEngine.Object;
    }
}
