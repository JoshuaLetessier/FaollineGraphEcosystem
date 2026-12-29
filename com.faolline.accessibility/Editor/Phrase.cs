namespace Faolline.Accessibility.Editor
{
    /// <summary>A sentence to show in the chosen language and to save in English.</summary>
    public readonly struct Phrase
    {
        /// <summary>In English, whatever the language.</summary>
        public string English { get; }

        /// <summary>In the chosen language.</summary>
        public string Text { get; }

        internal Phrase(string english, string text)
        {
            English = english;
            Text = text;
        }
    }
}
