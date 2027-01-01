using Faolline.GraphLocalization;
using Faolline.Graph;
using UnityEngine;

namespace Faolline.Graph.Localization.Tests
{
    /// <summary>A graph carrying localization flags. Alone in its file: Unity saves it as an asset.</summary>
    internal sealed class LocalizedTestGraph : BaseGraph, ILocalizedGraph
    {
        [SerializeField] private GraphLocalizationFlags _flags = new GraphLocalizationFlags();
        public GraphLocalizationFlags LocalizationFlags => _flags;
    }
}
