using System;
using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Preferences > Faolline: the language of the editor windows.</summary>
    internal static class LanguagePreferences
    {
        [SettingsProvider]
        private static SettingsProvider Provider()
            // The shared editor tools draw this page when it is there.
            => Type.GetType("Faolline.EditorTools.LanguagePreferences, com.faolline.foundation.editor") != null
                ? null
                : new SettingsProvider("Preferences/Faolline", SettingsScope.User)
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
