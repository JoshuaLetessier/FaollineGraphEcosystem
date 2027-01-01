using System;
using UnityEditor;
using UnityEditor.Build.Player;

/// <summary>
/// Compiles every script as a player would, which the test runner never does: code that only builds in the
/// Editor fails here. Run with -executeMethod CompilePlayer.Run; exits with 1 on failure.
/// </summary>
public static class CompilePlayer
{
    public static void Run()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var settings = new ScriptCompilationSettings { target = target, group = BuildPipeline.GetBuildTargetGroup(target) };
        var folder = "Temp/PlayerScripts";
        var count = PlayerBuildInterface.CompilePlayerScripts(settings, folder).assemblies?.Count ?? 0;
        Console.WriteLine(count > 0
            ? $"CompilePlayer: {count} assemblies compiled for {target}"
            : $"CompilePlayer: the player scripts do not compile for {target}");
        EditorApplication.Exit(count > 0 ? 0 : 1);
    }
}
