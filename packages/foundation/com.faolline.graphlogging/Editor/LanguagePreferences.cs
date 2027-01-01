using UnityEditor;

namespace Faolline.GraphLogging.Editor
{
    /// <summary>Preferences > Faolline: the language of the editor windows.</summary>
    internal static class LanguagePreferences
    {
        [SettingsProvider]
        private static SettingsProvider Provider() => new SettingsProvider("Preferences/Faolline", SettingsScope.User)
        {
            keywords = new[] { "language", "langue", "french", "français" },
            guiHandler = _ =>
            {
                var index = EditorGUILayout.Popup(Tr.T("Language of the windows"), Tr.French ? 1 : 0,
                    new[] { "English", "Français" });
                if (index == 1 != Tr.French) Tr.French = index == 1;
                EditorGUILayout.HelpBox(Tr.T("Windows already open change when reopened."), MessageType.None);
            }
        };
    }
}
