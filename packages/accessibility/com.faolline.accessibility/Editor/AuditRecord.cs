using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// What people decided: findings set aside, sounds that carry no information, manual checks. Saved in
    /// ProjectSettings, so it is shared through version control and never built.
    /// </summary>
    public sealed class AuditRecord
    {
        [Serializable]
        private sealed class Data
        {
            public List<SetAsideFinding> setAside = new List<SetAsideFinding>();
            public List<string> silent = new List<string>();
            public List<ManualEntry> manual = new List<ManualEntry>();
            public int screen = -1;
            public float mobileDpi = 400f;
        }

        private readonly string _path;
        private readonly Data _data = new Data();

        /// <summary>The record of this project.</summary>
        public static AuditRecord Project() => new AuditRecord("ProjectSettings/AccessibilityAudit.json");

        /// <summary>The record kept in <paramref name="path"/>.</summary>
        public AuditRecord(string path)
        {
            _path = path;
            if (File.Exists(path)) JsonUtility.FromJsonOverwrite(File.ReadAllText(path), _data);
        }

        /// <summary>The screen text sizes are judged for; the build target's until chosen.</summary>
        public AuditScreen Screen
        {
            get => _data.screen < 0 ? AuditScreens.For(EditorUserBuildSettings.activeBuildTarget) : (AuditScreen)_data.screen;
            set
            {
                _data.screen = (int)value;
                Save();
            }
        }

        /// <summary>The dots per inch of the mobile screen judged.</summary>
        public float MobileDpi
        {
            get => _data.mobileDpi;
            set
            {
                _data.mobileDpi = Mathf.Max(100f, value);
                Save();
            }
        }

        /// <summary>The findings set aside.</summary>
        public IReadOnlyList<SetAsideFinding> SetAsideFindings => _data.setAside;

        internal bool IsSetAside(string key) => _data.setAside.Any(f => f.key == key);

        /// <summary>Sets <paramref name="finding"/> aside for <paramref name="reason"/>.</summary>
        public void SetAside(AuditFinding finding, string reason) => SetAside(new[] { finding }, reason);

        /// <summary>Sets several findings aside for <paramref name="reason"/>, saving once.</summary>
        public void SetAside(IEnumerable<AuditFinding> findings, string reason)
        {
            var known = new HashSet<string>(_data.setAside.Select(f => f.key));
            foreach (var finding in findings)
                if (finding?.Key != null && known.Add(finding.Key))
                    _data.setAside.Add(new SetAsideFinding { key = finding.Key, label = finding.Label, reason = reason });
            Save();
        }

        /// <summary>Brings a set-aside finding back.</summary>
        public void Restore(string key)
        {
            _data.setAside.RemoveAll(f => f.key == key);
            Save();
        }

        /// <summary>Declares that a sound, or a folder of sounds, carries no information.</summary>
        public void SetSilent(string path, bool silent)
        {
            var guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;
            _data.silent.Remove(guid);
            if (silent) _data.silent.Add(guid);
            Save();
        }

        /// <summary>The sounds and folders declared, as they are now.</summary>
        public IEnumerable<string> SilentPaths
            => _data.silent.Select(AssetDatabase.GUIDToAssetPath).Where(p => !string.IsNullOrEmpty(p));

        internal bool IsSilent(string path)
            => SilentPaths.Any(s => path == s || path.StartsWith(s + "/", StringComparison.Ordinal));

        /// <summary>Saves the state and note of a manual check.</summary>
        public void SetManual(string id, bool done, string note)
        {
            _data.manual.RemoveAll(m => m.id == id);
            _data.manual.Add(new ManualEntry { id = id, done = done, note = note });
            Save();
        }

        /// <summary>Whether a manual check is ticked.</summary>
        public bool IsDone(string id) => _data.manual.Any(m => m.id == id && m.done);

        /// <summary>The note of a manual check.</summary>
        public string Note(string id) => _data.manual.FirstOrDefault(m => m.id == id)?.note ?? string.Empty;

        /// <summary>Manual checks not ticked yet.</summary>
        public int ManualLeft => ManualChecks.All.Count(c => !IsDone(c.Id));

        private void Save() => File.WriteAllText(_path, JsonUtility.ToJson(_data, true));
    }
}
