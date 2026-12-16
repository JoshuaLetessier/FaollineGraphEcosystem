namespace Faolline.GraphLocalization
{
    /// <summary>
    /// Optional companion of <see cref="ILocalizedAssetProvider"/>: resolves a localized asset in a given locale instead
    /// of the active one (e.g. English voices under French texts). Callers go through
    /// <see cref="TableScopedLookup.ResolveAsset{T}(ILocalizedAssetProvider, string, string, string)"/>; a provider that
    /// doesn't implement this keeps answering in the active locale.
    /// </summary>
    public interface ILocaleScopedLocalizedAssetProvider
    {
        /// <summary>
        /// Resolves the asset for <paramref name="key"/> in <paramref name="locale"/>, then in the locales Unity's
        /// settings fall back to. Reads the asset tables of <paramref name="table"/> only, or every one when null.
        /// Null when unknown or unassigned.
        /// </summary>
        T ResolveAssetInLocale<T>(string table, string key, string locale) where T : UnityEngine.Object;
    }
}
