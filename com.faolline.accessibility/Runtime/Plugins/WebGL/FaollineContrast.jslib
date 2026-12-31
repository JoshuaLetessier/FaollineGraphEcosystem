mergeInto(LibraryManager.library, {
    FaollineAccessibilityPrefersContrast: function () {
        if (!window.matchMedia) return 0;
        return window.matchMedia('(prefers-contrast: more)').matches
            || window.matchMedia('(forced-colors: active)').matches ? 1 : 0;
    }
});
