using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The audit: findings by check, what was set aside, and the manual checks.</summary>
    public sealed class AuditWindow : EditorWindow
    {
        private void OnEnable() => titleContent = new GUIContent(Tr.T("Accessibility audit"));

        private const string SetAsideKey = "set-aside";

        private readonly HashSet<AuditFinding> _selected = new HashSet<AuditFinding>();
        private const int PageSize = 50;

        private readonly Dictionary<string, int> _shown = new Dictionary<string, int>();
        private readonly HashSet<string> _folded = new HashSet<string> { SetAsideKey };
        private AuditRecord _record;
        private IReadOnlyList<AuditGroup> _groups;
        private int _scanned;
        private string _reason = string.Empty;
        private ScrollView _scroll;

        [MenuItem("Faolline/Accessibility/Audit")]
        public static void Open()
            => GetWindow<AuditWindow>(Tr.T("Accessibility audit")).minSize = new Vector2(420f, 240f);

        private void CreateGUI()
        {
            _record = AuditRecord.Project();
            var bar = new Toolbar();
            bar.Add(new ToolbarButton(Audit) { text = Tr.T("Run audit") });
            ScreenChoice(bar);
            rootVisualElement.Add(bar);
            _scroll = new ScrollView();
            _scroll.style.flexGrow = 1f;
            rootVisualElement.Add(_scroll);
            Redraw();
        }

        // The screen text sizes are judged for, shared with the project.
        private void ScreenChoice(Toolbar bar)
        {
            var names = new List<string> { Tr.T("Console"), Tr.T("PC / VR"), Tr.T("Mobile") };
            var screen = new PopupField<string>(names, (int)_record.Screen) { tooltip = Tr.T("The screen text sizes are judged for.") };
            var dpi = new FloatField("DPI") { value = _record.MobileDpi, isDelayed = true };
            dpi.labelElement.style.minWidth = 0f;
            dpi.style.width = 90f;
            dpi.style.display = _record.Screen == AuditScreen.Mobile ? DisplayStyle.Flex : DisplayStyle.None;
            screen.RegisterValueChangedCallback(_ =>
            {
                _record.Screen = (AuditScreen)screen.index;
                dpi.style.display = _record.Screen == AuditScreen.Mobile ? DisplayStyle.Flex : DisplayStyle.None;
                if (_groups != null) Audit();
            });
            dpi.RegisterValueChangedCallback(e =>
            {
                _record.MobileDpi = e.newValue;
                dpi.SetValueWithoutNotify(_record.MobileDpi);
                if (_groups != null) Audit();
            });
            bar.Add(screen);
            bar.Add(dpi);
        }

        private void Audit()
        {
            try
            {
                using var context = new AuditContext(AuditContext.BuildRoots());
                _scanned = context.AssetPaths.Count;
                _groups = Auditor.Run(context, _record, Auditor.Checks(),
                    (title, progress) => EditorUtility.DisplayCancelableProgressBar(Tr.T("Accessibility audit"), title, progress));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            _selected.Clear();
            _shown.Clear();
            Redraw();
        }

        private void Redraw()
        {
            if (_scroll == null) return;
            _scroll.Clear();
            if (_groups == null)
                Text(Tr.T("Run the audit to look at what goes into the build: enabled scenes, resources, preloaded and addressable assets."));
            else
            {
                Text(Tr.F("{0} findings · {1} manual checks left · {2} assets of the build looked at", _groups.Sum(g => g.Findings.Count), _record.ManualLeft, _scanned), true);
                SetAsideBar();
                foreach (var group in _groups) Group(group);
                SetAsideList();
            }
            Manual();
        }

        private Label Text(string text, bool bold = false, VisualElement parent = null)
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginLeft = 4f;
            if (bold) label.style.unityFontStyleAndWeight = FontStyle.Bold;
            (parent ?? _scroll).Add(label);
            return label;
        }

        // Takes the width the ticks and buttons leave, and wraps within it.
        private static void Fill(VisualElement element)
        {
            element.style.flexGrow = 1f;
            element.style.flexShrink = 1f;
            element.style.flexBasis = 0f;
        }

        private VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            parent.Add(row);
            return row;
        }

        private Foldout Fold(string key, string title)
        {
            var fold = new Foldout { text = title, value = !_folded.Contains(key) };
            fold.RegisterValueChangedCallback(e =>
            {
                if (e.target != fold) return;
                if (e.newValue) _folded.Remove(key);
                else _folded.Add(key);
            });
            _scroll.Add(fold);
            return fold;
        }

        private void SetAsideBar()
        {
            var row = Row(_scroll);
            var reason = new TextField(Tr.T("Reason")) { value = _reason };
            reason.style.flexGrow = 1f;
            reason.RegisterValueChangedCallback(e => _reason = e.newValue);
            row.Add(reason);
            row.Add(new Button(() => SetAside(_selected.ToList())) { text = Tr.T("Set aside the ticked ones") });
        }

        private void SetAside(List<AuditFinding> findings)
        {
            if (string.IsNullOrWhiteSpace(_reason))
            {
                ShowNotification(new GUIContent(Tr.T("Write the reason first.")));
                return;
            }
            _record.SetAside(findings, _reason.Trim());
            var gone = new HashSet<AuditFinding>(findings);
            foreach (var group in _groups) group.SetAside += group.Findings.RemoveAll(gone.Contains);
            _selected.Clear();
            Redraw();
        }

        // Thousands of rows would freeze the window: a page at a time.
        private int Shown(string key, int total)
            => System.Math.Min(total, _shown.TryGetValue(key, out var shown) ? shown : PageSize);

        private void More(VisualElement parent, string key, int shown, int total)
        {
            if (shown >= total) return;
            parent.Add(new Button(() => { _shown[key] = shown + PageSize; Redraw(); })
                { text = Tr.F("Show more ({0} left)", total - shown) });
        }

        private void Group(AuditGroup group)
        {
            var check = group.Check;
            var count = group.Error != null ? Tr.T("not checked") : group.Findings.Count == 0 ? Tr.T("nothing found") : group.Findings.Count.ToString();
            var fold = Fold(check.GetType().FullName, $"{check.Title} — {count}");
            Text(Tr.F("{0}. Hinders {1}.", check.Guideline, check.Hinders), parent: fold).style.opacity = 0.7f;
            if (group.Error != null) fold.Add(new HelpBox(group.Error, HelpBoxMessageType.Error));
            if (group.Findings.Count > 1)
            {
                var all = group.Findings.All(_selected.Contains);
                fold.Add(new Button(() =>
                {
                    if (all) _selected.ExceptWith(group.Findings);
                    else _selected.UnionWith(group.Findings);
                    Redraw();
                }) { text = all ? Tr.T("Untick all") : Tr.F("Tick all {0}", group.Findings.Count) });
            }
            var key = check.GetType().FullName;
            var shown = Shown(key, group.Findings.Count);
            foreach (var finding in group.Findings.Take(shown))
            {
                var row = Row(fold);
                var tick = new Toggle { value = _selected.Contains(finding) };
                tick.RegisterValueChangedCallback(e =>
                {
                    if (e.newValue) _selected.Add(finding);
                    else _selected.Remove(finding);
                });
                row.Add(tick);
                Fill(Text($"{finding.Message}\n{finding.Advice}", parent: row));
                row.Add(new Button(() => Select(finding)) { text = Tr.T("Show") });
                if (check is CaptionlessSoundCheck)
                    row.Add(new Button(() => Silence(group, finding)) { text = Tr.T("No information") });
            }
            More(fold, key, shown, group.Findings.Count);
        }

        private void Silence(AuditGroup group, AuditFinding finding)
        {
            _record.SetSilent(finding.AssetPath, true);
            group.Findings.Remove(finding);
            _selected.Remove(finding);
            Redraw();
        }

        private static void Select(AuditFinding finding)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(finding.AssetPath);
            Object target = asset;
            // In a scene that is open, the object itself.
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(finding.AssetPath);
            if (scene.isLoaded && finding.Place.Length > 0)
                foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (finding.Place.StartsWith(AuditContext.PlaceOf(transform), System.StringComparison.Ordinal))
                        target = transform.gameObject;
            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        private void SetAsideList()
        {
            var silent = _record.SilentPaths.ToList();
            var fold = Fold(SetAsideKey, Tr.F("Set aside — {0} findings, {1} silent sounds or folders", _record.SetAsideFindings.Count, silent.Count));
            var shown = Shown(SetAsideKey, _record.SetAsideFindings.Count);
            foreach (var aside in _record.SetAsideFindings.Take(shown).ToList())
                Restorable(fold, $"{aside.label}  —  {aside.reason}", () => _record.Restore(aside.key));
            More(fold, SetAsideKey, shown, _record.SetAsideFindings.Count);
            foreach (var path in silent)
                Restorable(fold, Tr.F("No information: {0}", path), () => _record.SetSilent(path, false));
        }

        private void Restorable(VisualElement parent, string label, System.Action restore)
        {
            var row = Row(parent);
            Fill(Text(label, parent: row));
            row.Add(new Button(() => { restore(); Redraw(); }) { text = Tr.T("Restore (then run again)") });
        }

        private void Manual()
        {
            var fold = Fold("manual", Tr.F("To check by hand — {0} left", _record.ManualLeft));
            Text(Tr.T("No tool can tell these. An audit without findings does not mean the game is accessible."), parent: fold)
                .style.opacity = 0.7f;
            foreach (var check in ManualChecks.All)
            {
                var row = Row(fold);
                var tick = new Toggle { value = _record.IsDone(check.Id) };
                var note = new TextField { value = _record.Note(check.Id), isDelayed = true };
                tick.RegisterValueChangedCallback(e => { _record.SetManual(check.Id, e.newValue, note.value); Redraw(); });
                note.RegisterValueChangedCallback(e => _record.SetManual(check.Id, tick.value, e.newValue));
                row.Add(tick);
                // The note goes under its question: side by side, a narrow window leaves the question no width.
                var column = new VisualElement();
                Fill(column);
                row.Add(column);
                Text($"{check.Question}  ({check.Guideline})", parent: column);
                column.Add(note);
            }
        }

        // A folder of sounds declared at once, from the Project window.
        [MenuItem("Assets/Faolline/Accessibility: sounds carry no information")]
        private static void DeclareSilent()
        {
            var record = AuditRecord.Project();
            foreach (var guid in Selection.assetGUIDs) record.SetSilent(AssetDatabase.GUIDToAssetPath(guid), true);
        }
    }
}
