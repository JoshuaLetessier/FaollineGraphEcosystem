using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.Localization;

/// <summary>Gives the project built by CI the two locales that the com.unity.localization tests need.</summary>
[InitializeOnLoad]
internal sealed class CiLocales : ICallbacks
{
    static CiLocales() => ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new CiLocales());

    public void RunStarted(ITestAdaptor testsToRun)
    {
        foreach (var code in new[] { "en", "fr-FR" })
        {
            if (LocalizationEditorSettings.GetLocales().Any(l => l.Identifier.Code == code)) continue;
            var locale = Locale.CreateLocale(code);
            AssetDatabase.CreateAsset(locale, $"Assets/CiLocale_{code}.asset");
            LocalizationEditorSettings.AddLocale(locale);
        }
        AssetDatabase.SaveAssets();
    }

    public void RunFinished(ITestResultAdaptor result) { }
    public void TestStarted(ITestAdaptor test) { }
    public void TestFinished(ITestResultAdaptor result) { }
}
