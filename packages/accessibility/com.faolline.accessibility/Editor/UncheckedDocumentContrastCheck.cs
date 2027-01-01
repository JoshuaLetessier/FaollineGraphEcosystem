namespace Faolline.Accessibility.Editor
{
    /// <summary>Texts of interface documents whose contrast depends on what is behind the interface.</summary>
    public sealed class UncheckedDocumentContrastCheck : DocumentContrastCheck
    {
        /// <inheritdoc/>
        public override string Title => Tr.T("Interface texts whose contrast to check (the scene, an image or another interface may be behind)");

        private protected override ContrastVerdict Wanted => ContrastVerdict.ToCheck;
    }
}
