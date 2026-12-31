namespace Faolline.Accessibility.Editor
{
    /// <summary>Canvas texts that do not stand out from their background.</summary>
    public sealed class LowCanvasContrastCheck : CanvasContrastCheck
    {
        /// <inheritdoc/>
        public override string Title => Tr.T("Canvas texts with too little contrast (not measured: colours given by code, hover, focus, pressed, words coloured inside a text, world texts, images and icons)");

        private protected override ContrastVerdict Wanted => ContrastVerdict.TooLow;
    }
}
