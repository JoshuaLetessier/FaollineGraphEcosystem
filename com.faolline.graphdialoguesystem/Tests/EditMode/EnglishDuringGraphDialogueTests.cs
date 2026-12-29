using Faolline.GraphLogging.Editor;
using NUnit.Framework;

/// <summary>The tests read the windows in English, whatever the developer chose. Outside any namespace: the whole
/// assembly.</summary>
[SetUpFixture]
public sealed class EnglishDuringGraphDialogueTests
{
    [OneTimeSetUp]
    public void Fix() => Tr.Override = false;

    [OneTimeTearDown]
    public void Release() => Tr.Override = null;
}
