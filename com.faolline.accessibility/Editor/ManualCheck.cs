namespace Faolline.Accessibility.Editor
{
    /// <summary>Something only a person can check.</summary>
    public sealed class ManualCheck
    {
        /// <summary>Stable name in the record.</summary>
        public string Id { get; }

        /// <summary>The question.</summary>
        public string Question { get; }

        /// <summary>The recommendation asking for it.</summary>
        public string Guideline { get; }

        internal ManualCheck(string id, string question, string guideline)
        {
            Id = id;
            Question = question;
            Guideline = guideline;
        }
    }
}
