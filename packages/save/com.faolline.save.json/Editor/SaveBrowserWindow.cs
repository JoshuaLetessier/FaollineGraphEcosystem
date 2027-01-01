using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json.Linq;

namespace Faolline.Save
{
    namespace Json
    {
        namespace Editor
        {
            /// <summary>
            /// Lists, previews, deletes and wipes the *.json save files written by
            /// JsonSaveSystem&lt;T&gt; - including any SaveMetadata and screenshot sidecar
            /// (&lt;key&gt;.png) saved alongside them - without having to dig through
            /// persistentDataPath by hand. PlayerPrefs saves aren't covered here: PlayerPrefs
            /// has no enumeration API, so there's nothing to browse outside of a live
            /// PlayerPrefsSaveSystem&lt;T&gt; instance.
            /// </summary>
            public class SaveBrowserWindow : EditorWindow
            {
                private string _saveDirectory;
                private Vector2 _listScroll;
                private Vector2 _previewScroll;
                private string _selectedFile;
                private string _previewContent;
                private SaveMetadata _selectedMetadata;
                private Texture2D _selectedThumbnail;

                [MenuItem("Window/Save System/Save Browser (JSON)")]
                public static void ShowWindow()
                {
                    GetWindow<SaveBrowserWindow>("Save Browser");
                }

                private void OnEnable()
                {
                    _saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
                }

                private void OnDisable()
                {
                    DestroyThumbnail();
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

                private void DrawFileList(List<string> files)
                {
                    EditorGUILayout.BeginVertical(GUILayout.Width(220));
                    _listScroll = EditorGUILayout.BeginScrollView(_listScroll);

                    foreach (var file in files)
                    {
                        string key = Path.GetFileNameWithoutExtension(file);
                        bool selected = file == _selectedFile;
                        if (GUILayout.Toggle(selected, key, "Button") && !selected)
                        {
                            SelectFile(file);
                        }
                    }

                    EditorGUILayout.EndScrollView();
                    EditorGUILayout.EndVertical();
                }

                private void SelectFile(string file)
                {
                    _selectedFile = file;
                    _previewContent = SafeReadPreview(file);
                    _selectedMetadata = TryReadMetadata(file);

                    DestroyThumbnail();
                    byte[] screenshot = TryReadScreenshotBytes(file);
                    if (screenshot != null)
                    {
                        var texture = new Texture2D(2, 2);
                        if (ImageConversion.LoadImage(texture, screenshot))
                        {
                            _selectedThumbnail = texture;
                        }
                        else
                        {
                            DestroyImmediate(texture);
                        }
                    }
                }

                private void DrawPreview()
                {
                    EditorGUILayout.BeginVertical();

                    if (_selectedFile != null && File.Exists(_selectedFile))
                    {
                        EditorGUILayout.LabelField(Path.GetFileName(_selectedFile));
                        EditorGUILayout.LabelField("Last modified", File.GetLastWriteTime(_selectedFile).ToString());
                        EditorGUILayout.LabelField("Size", $"{new FileInfo(_selectedFile).Length} bytes");

                        DrawMetadata();

                        if (_selectedThumbnail != null)
                        {
                            GUILayout.Label(_selectedThumbnail, GUILayout.MaxWidth(160), GUILayout.MaxHeight(160));
                        }

                        _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll, GUILayout.ExpandHeight(true));
                        EditorGUILayout.TextArea(_previewContent, GUILayout.ExpandHeight(true));
                        EditorGUILayout.EndScrollView();

                        if (GUILayout.Button("Delete this save"))
                        {
                            string fileName = Path.GetFileName(_selectedFile);
                            if (EditorUtility.DisplayDialog("Delete save", $"Delete '{fileName}'? This cannot be undone.", "Delete", "Cancel"))
                            {
                                DeleteWithSidecar(_selectedFile);
                                _selectedFile = null;
                                _previewContent = null;
                                _selectedMetadata = null;
                                DestroyThumbnail();
                            }
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Select a save on the left to preview it.", MessageType.None);
                    }

                    EditorGUILayout.EndVertical();
                }

                private void DrawMetadata()
                {
                    if (_selectedMetadata == null)
                    {
                        return;
                    }

                    EditorGUILayout.Space();
                    if (!string.IsNullOrEmpty(_selectedMetadata.SlotName))
                    {
                        EditorGUILayout.LabelField("Slot name", _selectedMetadata.SlotName);
                    }
                    EditorGUILayout.LabelField("Saved at (UTC)", _selectedMetadata.SavedAtUtc.ToString("u"));
                    if (_selectedMetadata.PlaytimeSeconds.HasValue)
                    {
                        var playtime = TimeSpan.FromSeconds(_selectedMetadata.PlaytimeSeconds.Value);
                        EditorGUILayout.LabelField("Playtime", playtime.ToString(@"hh\:mm\:ss"));
                    }
                    EditorGUILayout.Space();
                }

                private void DrawWipeAllButton(List<string> files)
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
                                DeleteWithSidecar(file);
                            }
                            _selectedFile = null;
                            _previewContent = null;
                            _selectedMetadata = null;
                            DestroyThumbnail();
                        }
                    }

                    GUI.backgroundColor = previous;
                    GUI.enabled = true;
                }

                private void DestroyThumbnail()
                {
                    if (_selectedThumbnail != null)
                    {
                        DestroyImmediate(_selectedThumbnail);
                        _selectedThumbnail = null;
                    }
                }

                private static void DeleteWithSidecar(string jsonPath)
                {
                    File.Delete(jsonPath);

                    string screenshotPath = Path.ChangeExtension(jsonPath, "png");
                    if (File.Exists(screenshotPath))
                    {
                        File.Delete(screenshotPath);
                    }
                }

                private static byte[] TryReadScreenshotBytes(string jsonPath)
                {
                    string screenshotPath = Path.ChangeExtension(jsonPath, "png");
                    return File.Exists(screenshotPath) ? File.ReadAllBytes(screenshotPath) : null;
                }

                // Best-effort preview only: does not verify the checksum, so a corrupted file
                // just shows no metadata instead of surfacing an error like Load() would.
                private static SaveMetadata TryReadMetadata(string jsonPath)
                {
                    try
                    {
                        string content = File.ReadAllText(jsonPath);
                        int separatorIndex = content.IndexOf("\n---CHECKSUM---\n", StringComparison.Ordinal);
                        string json = separatorIndex >= 0 ? content.Substring(0, separatorIndex) : content;

                        JToken root = JToken.Parse(json);
                        if (root is JObject rootObject && rootObject.TryGetValue("__metadata__", out JToken metadataToken))
                        {
                            return metadataToken.ToObject<SaveMetadata>();
                        }
                    }
                    catch
                    {
                        // Ignored - preview simply shows no metadata for this file.
                    }

                    return null;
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
