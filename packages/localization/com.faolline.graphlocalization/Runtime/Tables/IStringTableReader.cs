namespace Faolline.GraphLocalization
{
    /// <summary>
    /// The one place a lookup opens a text collection of one of Unity's localization systems. Also lets tests observe
    /// exactly which collections a lookup opened (the point of table-targeted lookups).
    /// </summary>
    internal interface IStringTableReader
    {
        /// <summary>
        /// True when <paramref name="collection"/> defines <paramref name="key"/> (whether or not it is translated).
        /// <paramref name="value"/> is the selected-locale text, else the first non-empty text of any locale, else
        /// empty.
        /// </summary>
        bool TryRead(string collection, string key, out string value);
    }
}
