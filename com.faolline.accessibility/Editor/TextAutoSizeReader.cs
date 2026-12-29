using System;
using System.Reflection;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// The shrink-to-fit setting a text ends up with. Unity gives it for inline styles only: the computed style, which
    /// also holds what style sheets say, is internal and returned by reference. No code is emitted, so that the
    /// assembly compiles under every editor compatibility level.
    /// </summary>
    internal static class TextAutoSizeReader
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Func<VisualElement, TextAutoSize> Read = Find();

        public static TextAutoSize Of(VisualElement element) => Read?.Invoke(element) ?? default;

        private static Func<VisualElement, TextAutoSize> Find()
        {
            var style = typeof(VisualElement).GetProperty("computedStyle", Any)?.GetGetMethod(true);
            var type = style?.ReturnType.GetElementType();
            var size = type?.GetProperty("unityTextAutoSize", Any);
            if (size == null) return null;
            return (Func<VisualElement, TextAutoSize>)typeof(TextAutoSizeReader).GetMethod(nameof(Build), Any)
                .MakeGenericMethod(type).Invoke(null, new object[] { style, size });
        }

        private delegate ref T Getter<T>(VisualElement element);

        private static Func<VisualElement, TextAutoSize> Build<T>(MethodInfo style, PropertyInfo size)
        {
            var get = (Getter<T>)style.CreateDelegate(typeof(Getter<T>));
            return element =>
            {
                object copy = get(element);
                return (TextAutoSize)size.GetValue(copy);
            };
        }
    }
}
