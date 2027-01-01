namespace Faolline.Graph.Dialogue
{
    /// <summary>
    /// A plain node handle (no type-specific methods) for nodes that only need the shared wiring surface —
    /// e.g. the End node returned by <see cref="DialogueGraphBuilder.AddEnd"/>.
    /// </summary>
    public sealed class DialogueBasicHandle : DialogueNodeHandle<DialogueBasicHandle>
    {
        internal DialogueBasicHandle(DialogueGraphBuilder owner, Faolline.Graph.BaseNodeData node)
            : base(owner, node) { }
    }
}
