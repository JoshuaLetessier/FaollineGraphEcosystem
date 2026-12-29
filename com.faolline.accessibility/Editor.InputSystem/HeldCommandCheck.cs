using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Commands that must be held. Whether another way is offered cannot be told: they are to be checked.</summary>
    public sealed class HeldCommandCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Held commands, to check");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 107 (no holding required)");
        public string Hinders => Tr.T("players who cannot keep a button pressed");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            foreach (var (path, asset) in context.Assets<InputActionAsset>())
            foreach (var action in asset.actionMaps.SelectMany(m => m.actions))
            {
                if (!Holds(action.interactions) && !action.bindings.Any(b => Holds(b.interactions))) continue;
                var name = $"{action.actionMap.name}/{action.name}";
                findings.Add(new AuditFinding(path, Tr.P("The command '{0}' must be held.", name),
                    Tr.T("Offer press or toggle instead (HeldInput), then set this aside."), name));
            }
        }

        private static bool Holds(string interactions) => interactions != null && interactions.Contains("Hold");
    }
}
