using System;
using Faolline.GraphCore;

// Kept in its own namespace so a consumer importing both Faolline.GraphCore and Faolline.GraphStandard gets a
// single ClearCollectionAction (the GraphCore one) instead of a CS0104 ambiguity. Assets reference this script by
// its .meta GUID, not its namespace, so existing assets typed as the old class keep loading.
namespace Faolline.GraphStandard.Legacy
{
    /// <summary>Back-compat subclass — the canonical implementation lives in
    /// <see cref="Faolline.GraphCore.ClearCollectionAction"/>. Only here so assets created with the old
    /// <c>Faolline.GraphStandard.ClearCollectionAction</c> type keep loading; new graphs use the GraphCore type.</summary>
    [Obsolete("Use Faolline.GraphCore.ClearCollectionAction. This back-compat subclass only keeps old assets loading.")]
    public class ClearCollectionAction : GraphCore.ClearCollectionAction { }
}
