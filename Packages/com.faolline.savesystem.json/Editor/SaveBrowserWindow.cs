using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SaveSystem
{
    namespace SSJson
    {
        namespace Editor
        {
            /// <summary>
            /// Lists, previews, deletes and wipes the *.json save files written by
            /// JsonSaveSystem&lt;T&gt;, without having to dig through persistentDataPath by hand.
            /// PlayerPrefs saves aren't covered here: PlayerPrefs has no enumeration API, so
            /// there's nothing to browse outside of a live PlayerPrefsSaveSystem&lt;T&gt; instance.
            /// </summary>
            public class SaveBrowserWindow : EditorWindow
            {
                private string _saveDirectory;
                private Vector2 _listScroll;
                private Vector2 _previewScroll;
                private string _selectedFile;
                private string _previewContent;

                [MenuItem("Window/Save System/Save Browser (JSON)")]
                public static void ShowWindow()
                {
                    GetWindow<SaveBrowserWindow>("Save Browser");
                }

                private void OnEnable()
                {
                    _saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
                }

                private void OnGUI()
                {
                    EditorGUILayout.LabelField("Save directory", _saveDirectory);
                    EditorGUILayout.Space();

                    if (!Directory.Exists(_saveDirectory))
                    {
                        EditorGUILayout.HelpBox(
                            "No Saves folder yet - nothing has been saved with JsonSaveSystem in this Editor session.",
                            MessageType.Info);
                        return;
                    }

                    var files = Directory.GetFiles(_saveDirectory, "*.json")
                        .OrderByDescending(File.GetLastWriteTime)
                        .ToList();

                    EditorGUILayout.LabelField($"{files.Count} save file(s)", EditorStyles.boldLabel);

                    EditorGUILayout.BeginHorizontal();
                    DrawFileList(files);
                    DrawPreview();
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.Space();
                    DrawWipeAllButton(files);
                }

                private void DrawFileList(System.Collections.Generic.List<string> files)
                {
                    EditorGUILayout.BeginVertical(GUILayout.Width(220));
                    _listScroll = EditorGUILayout.BeginScrollView(_listScroll);

                    foreach (var file in files)
                    {
                        string key = Path.GetFileNameWithoutExtension(file);
                        bool selected = file == _selectedFile;
                        if (GUILayout.Toggle(selected, key, "Button") && !selected)
                        {
                            _selectedFile = file;
                            _previewContent = SafeReadPreview(file);
                        }
                    }

                    EditorGUILayout.EndScrollView();
                    EditorGUILayout.EndVertical();
                }

                private void DrawPreview()
                {
                    EditorGUILayout.BeginVertical();

                    if (_selectedFile != null && File.Exists(_selectedFile))
                    {
                        EditorGUILayout.LabelField(Path.GetFileName(_selectedFile));
                        EditorGUILayout.LabelField("Last modified", File.GetLastWriteTime(_selectedFile).ToString());
                        EditorGUILayout.LabelField("Size", $"{new FileInfo(_selectedFile).Length} bytes");

                        _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll, GUILayout.ExpandHeight(true));
                        EditorGUILayout.TextArea(_previewContent, GUILayout.ExpandHeight(true));
                        EditorGUILayout.EndScrollView();

                        if (GUILayout.Button("Delete this save"))
                        {
                            string fileName = Path.GetFileName(_selectedFile);
                            if (EditorUtility.DisplayDialog("Delete save", $"Delete '{fileName}'? This cannot be undone.", "Delete", "Cancel"))
                            {
                                File.Delete(_selectedFile);
                                _selectedFile = null;
                                _previewContent = null;
                            }
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Select a save on the left to preview it.", MessageType.None);
                    }

                    EditorGUILayout.EndVertical();
                }

                private void DrawWipeAllButton(System.Collections.Generic.List<string> files)
                {
                    GUI.enabled = files.Count > 0;
                    Color previous = GUI.backgroundColor;
                    GUI.backgroundColor = Color.red;

                    if (GUILayout.Button("Wipe all saves"))
                    {
                        if (EditorUtility.DisplayDialog(
                                "Wipe all saves",
                                $"Delete all {files.Count} save file(s) in:\n{_saveDirectory}\n\nThis cannot be undone.",
                                "Wipe all", "Cancel"))
                        {
                            foreach (var file in files)
                            {
                                File.Delete(file);
                            }
                            _selectedFile = null;
                            _previewContent = null;
                        }
                    }

                    GUI.backgroundColor = previous;
                    GUI.enabled = true;
                }

                private static string SafeReadPreview(string path)
                {
                    try
                    {
                        return File.ReadAllText(path);
                    }
                    catch (Exception e)
                    {
                        return $"<could not read file: {e.Message}>";
                    }
                }
            }
        }
    }
}
