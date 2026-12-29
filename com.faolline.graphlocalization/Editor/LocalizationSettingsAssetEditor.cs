using Faolline.GraphLogging.Editor;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    [CustomEditor(typeof(LocalizationSettingsAsset))]
    public sealed class LocalizationSettingsAssetEditor : UnityEditor.Editor
    {
        private SerializedProperty _mode;
        private SerializedProperty _tableMode;
        private SerializedProperty _localeValidation;
        private SerializedProperty _playerStrictMode;

        private static readonly string[] _validationHelp =
        {
            Tr.T("Permissive — Gaps accepted silently. Use during early development when translations are not ready."),
            Tr.T("Warn — Log a warning for each untranslated locale. Default: catches problems without blocking iteration."),
            Tr.T("Strict — Log gaps as errors. Use as a pre-release QA gate to enforce complete translations."),
        };
        private static readonly MessageType[] _validationMsgType = { MessageType.None, MessageType.Warning, MessageType.Error };

        private static readonly string[] _strictModeHelp =
        {
            Tr.T("Permissive — Missing keys fall back to #key silently. Safe for production builds."),
            Tr.T("Audit — Fall back to #key, log a warning, and record missing keys in MissingKeys. Default."),
            Tr.T("Strict — Throw LocalizationException on the first missing key. Use in automated QA or CI test runs."),
        };
        private static readonly MessageType[] _strictModeMsgType = { MessageType.None, MessageType.Warning, MessageType.Error };

        private SerializedProperty _csvLocales;
        private SerializedProperty _csvOutputFolder;
        private SerializedProperty _unitySourceLocale;
        private SerializedProperty _autoBuild;

        private void OnEnable()
        {
            _mode = serializedObject.FindProperty("_mode");
            _tableMode = serializedObject.FindProperty("_unityTableMode");
            _unitySourceLocale = serializedObject.FindProperty("_unitySourceLocale");
            _localeValidation = serializedObject.FindProperty("_localeValidation");
            _playerStrictMode = serializedObject.FindProperty("_playerStrictMode");
            _csvLocales = serializedObject.FindProperty("_csvLocales");
            _csvOutputFolder = serializedObject.FindProperty("_csvOutputFolder");
            _autoBuild = serializedObject.FindProperty("_autoBuild");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField(Tr.T("Provider"), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_mode);
            if (_mode.enumValueIndex == (int)LocalizationMode.UnityLocalization)
            {
                EditorGUILayout.PropertyField(_tableMode, new GUIContent(Tr.T("Tables To Generate")));
                EditorGUILayout.PropertyField(_unitySourceLocale, new GUIContent(Tr.T("Source Locale")));
                EditorGUILayout.HelpBox(Tr.F("Tables: {0}.\nBuild All Tables generates:\n• Text — text tables only.\n• Asset — asset tables per type (Audio, Sprite…), only for flagged nodes.\n• Both — text tables + per-type asset tables.\nSource Locale = the language the authored text is written in (its column is pre-filled). Empty: Project Locale, else first configured locale (with a build warning).", TableStores.ActiveLabel),
                    MessageType.None);
            }
            else // Csv
            {
                EditorGUILayout.PropertyField(_csvLocales, new GUIContent(Tr.T("CSV Locales")));
                EditorGUILayout.PropertyField(_csvOutputFolder, new GUIContent(Tr.T("CSV Output Folder")));
                EditorGUILayout.HelpBox(Tr.T("Build All Tables writes one CSV per lib here. The first locale is the source column (pre-filled from node/choice/speaker text)."), MessageType.None);
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(Tr.T("Editor"), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_autoBuild, new GUIContent(Tr.T("Auto Build On Save")));

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(Tr.T("Build-time Validation"), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_localeValidation, new GUIContent(Tr.T("Locale Validation")));
            var valIdx = Mathf.Clamp(_localeValidation.enumValueIndex, 0, _validationHelp.Length - 1);
            EditorGUILayout.HelpBox(_validationHelp[valIdx], _validationMsgType[valIdx]);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(Tr.T("Runtime Playback"), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_playerStrictMode, new GUIContent(Tr.T("Player Strict Mode")));
            var strictIdx = Mathf.Clamp(_playerStrictMode.enumValueIndex, 0, _strictModeHelp.Length - 1);
            EditorGUILayout.HelpBox(_strictModeHelp[strictIdx], _strictModeMsgType[strictIdx]);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
