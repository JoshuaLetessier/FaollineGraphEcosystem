using System;

namespace Faolline.Accessibility.Editor
{
    /// <summary>A finding judged not to be a problem, and why.</summary>
    [Serializable]
    public sealed class SetAsideFinding
    {
        public string key;
        public string label;
        public string reason;
    }
}
