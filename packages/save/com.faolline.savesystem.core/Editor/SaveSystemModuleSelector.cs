using System;
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class SaveSystemModuleSelector : EditorWindow
{
    private static string manifestPath = Path.Combine(Directory.GetCurrentDirectory(), "Packages/manifest.json");
    private static string moduleConfigPath = Path.Combine(Directory.GetCurrentDirectory(), "Packages/com.faolline.savesystem.core/Editor/SaveSystemModules.json");

    private Dictionary<string, string> moduleUrls = new Dictionary<string, string>();
    private Dictionary<string, bool> moduleToggles = new Dictionary<string, bool>();

    private ListRequest listRequest;
    private bool isCheckingPackages = true;

    [MenuItem("Window/Save System Modules")]
    public static void ShowWindow()
    {
        GetWindow<SaveSystemModuleSelector>("Save System Modules");
    }

    private void OnEnable()
    {
        LoadModulesFromJson();
        listRequest = Client.List();
        isCheckingPackages = true;
    }

    private void LoadModulesFromJson()
    {
        if (!File.Exists(moduleConfigPath))
        {
            Debug.LogError($"Module config file not found at {moduleConfigPath}");
            return;
        }

        string jsonContent = File.ReadAllText(moduleConfigPath);
        ModuleList moduleList = JsonConvert.DeserializeObject<ModuleList>(jsonContent);

        foreach (var module in moduleList.modules)
        {
            moduleUrls[module.package] = module.url;
            moduleToggles[module.package] = false;
        }
    }

    private void OnGUI()
    {
        GUILayout.Space(5);
        GUILayout.Label("🔧 Save System Modules", EditorStyles.boldLabel);
        GUILayout.Space(5);
        
        if (isCheckingPackages)
        {
            EditorGUILayout.HelpBox("Checking installed packages...", MessageType.Info);
            return;
        }

        EditorGUILayout.BeginVertical("box"); // Ajoute une boîte autour des modules pour améliorer la visibilité
        
        var keys = new List<string>(moduleToggles.Keys); // 🔥 Stocke les clés avant l'itération

        for (int i = 0; i < keys.Count; i++)
        {
            string module = keys[i];
            moduleToggles[module] = EditorGUILayout.ToggleLeft(ObjectNames.NicifyVariableName(module), moduleToggles[module]);
        }

        EditorGUILayout.EndVertical();

        GUILayout.Space(10);

        GUI.enabled = true; // Désactiver le bouton si aucun changement
        if (GUILayout.Button("✅ Apply Changes", GUILayout.Height(30)))
        {
            UpdateManifest();
        }
    }

    private void UpdateManifest()
    {
        if (!File.Exists(manifestPath))
        {
            Debug.LogError("manifest.json not found! Make sure this is a Unity project.");
            return;
        }

        try
        {
            string manifestContent = File.ReadAllText(manifestPath);
            JObject manifest = JObject.Parse(manifestContent);

            if (manifest["dependencies"] is not JObject dependencies)
            {
                dependencies = new JObject();
                manifest["dependencies"] = dependencies;
            }

            bool changed = false;

            foreach (var module in moduleToggles.Keys)
            {
                string packageUrl = moduleUrls[module];
                bool alreadyPresent = dependencies[module] != null;

                if (moduleToggles[module] && !alreadyPresent)
                {
                    dependencies[module] = packageUrl;
                    changed = true;
                }
                else if (!moduleToggles[module] && alreadyPresent)
                {
                    dependencies.Remove(module);
                    changed = true;
                }
            }

            if (!changed)
            {
                Debug.Log("ℹ️ No changes to apply to manifest.json.");
                return;
            }

            File.WriteAllText(manifestPath, manifest.ToString(Formatting.Indented));
            Debug.Log("✅ Package manifest updated. Refreshing UPM...");
            Client.Resolve();
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Failed to update manifest.json: {e.Message}");
        }
    }

    private void Update()
    {
        if (listRequest != null && listRequest.IsCompleted && isCheckingPackages)
        {
            isCheckingPackages = false;
            foreach (var package in listRequest.Result)
            {
                if (moduleToggles.ContainsKey(package.name))
                {
                    moduleToggles[package.name] = true;
                }
            }
            Repaint();
        }
    }

    [System.Serializable]
    private class ModuleList
    {
        public List<Module> modules;
    }

    [System.Serializable]
    private class Module
    {
        public string name;
        public string package;
        public string url;
    }
}
