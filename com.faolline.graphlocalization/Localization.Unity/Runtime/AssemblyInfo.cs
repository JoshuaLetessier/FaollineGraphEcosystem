#if GRAPHLOCALIZATION_UNITY_LOCALIZATION
using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

// Only reached by name (LocalizationSettingsAsset), so code stripping would not look at it.
[assembly: AlwaysLinkAssembly]
[assembly: InternalsVisibleTo("com.faolline.graphlocalization.Localization.Unity.Tests.EditMode")]
#endif
