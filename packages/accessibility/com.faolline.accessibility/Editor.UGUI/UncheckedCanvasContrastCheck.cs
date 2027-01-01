namespace Faolline.Accessibility.Editor
{
    /// <summary>Canvas texts whose contrast depends on what is behind the interface.</summary>
    public sealed class UncheckedCanvasContrastCheck : CanvasContrastCheck
    {
        /// <inheritdoc/>
        public override string Title => Tr.T("Canvas texts whose contrast to check (the scene, an image or another interface may be behind)");

        private protected override ContrastVerdict Wanted => ContrastVerdict.ToCheck;
    }
}
