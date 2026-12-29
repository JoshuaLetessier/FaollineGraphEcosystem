using System.Collections.Generic;

namespace Faolline.Accessibility.Editor
{
    /// <summary>French for the texts of an editor assembly; found on its own. Needs a parameterless constructor.</summary>
    public interface IFrenchTexts
    {
        /// <summary>The French of each English text.</summary>
        IReadOnlyDictionary<string, string> French { get; }
    }
}
