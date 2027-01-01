namespace Faolline.Graph.GameFlow
{
    /// <summary>
    /// Marks an <see cref="ISceneLoader"/> that loads nothing (an editor dry Run): actions skip what only makes sense
    /// once a real scene arrives (e.g. <see cref="LoadSceneAction.SetActiveOnLoad"/>, which waits for Unity's
    /// scene-loaded event).
    /// </summary>
    public interface ISimulatedSceneLoader : ISceneLoader { }
}
