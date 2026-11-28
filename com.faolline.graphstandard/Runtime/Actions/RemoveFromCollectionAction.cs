using System;
using Faolline.GraphCore;

// Kept in its own namespace so a consumer importing both Faolline.GraphCore and Faolline.GraphStandard gets a
// single RemoveFromCollectionAction (the GraphCore one) instead of a CS0104 ambiguity. Assets reference this script by
// its .meta GUID, not its namespace, so existing assets typed as the old class keep loading.
namespace Faolline.GraphStandard.Legacy
{
    /// <summary>Back-compat subclass — the canonical implementation lives in
    /// <see cref="Faolline.GraphCore.RemoveFromCollectionAction"/>. Only here so assets created with the old
    /// <c>Faolline.GraphStandard.RemoveFromCollectionAction</c> type keep loading; new graphs use the GraphCore type.</summary>
    [Obsolete("Use Faolline.GraphCore.RemoveFromCollectionAction. This back-compat subclass only keeps old assets loading.")]
    public class RemoveFromCollectionAction : GraphCore.RemoveFromCollectionAction { }
}
