namespace Faolline.Accessibility
{
    /// <summary>A caption to show now.</summary>
    public readonly struct ShownCaption
    {
        /// <summary>The entry it comes from.</summary>
        public CaptionEntry Entry { get; }

        /// <summary>The translated text, cut in lines.</summary>
        public string Text { get; }

        /// <summary>The side of the sound, as the listener stands now.</summary>
        public CaptionDirection Direction { get; }

        /// <summary>Seconds left; infinite for a caption that stays while its sound plays.</summary>
        public float Remaining { get; }

        internal ShownCaption(CaptionEntry entry, string text, CaptionDirection direction, float remaining)
        {
            Entry = entry;
            Text = text;
            Direction = direction;
            Remaining = remaining;
        }
    }
}
