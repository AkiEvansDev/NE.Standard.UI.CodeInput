using System;
using System.Collections.Generic;
using NE.Standard.UI.Abstractions.Binding.Properties;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Primitives.Annotations;

namespace NE.Standard.UI.CodeInput;

/// <summary>
/// A Markdown-aware control (<see cref="CodeInputComponent"/> or <see cref="MarkdownDisplayComponent"/>) whose built-in Markdown runs
/// and custom delimited or token spans can be styled.
/// </summary>
public interface IMarkdownStyledComponent : IVisualComponent
{
    /// <summary>
    /// Gets the registered property key for <see cref="MarkStyles"/>.
    /// </summary>
    static UIProperty MarkStylesProperty { get; } = new(nameof(MarkStyles));

    /// <summary>
    /// Gets the registered property key for <see cref="SpanStyles"/>.
    /// </summary>
    static UIProperty SpanStylesProperty { get; } = new(nameof(SpanStyles));

    /// <summary>
    /// Gets or sets the styles Markdown's own runs are drawn in, configured via <see cref="MarkdownStyledComponentExtensions.SetMarkStyle"/>.
    /// </summary>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    IReadOnlyList<UIMarkdownMarkStyle>? MarkStyles { get; set; }

    /// <summary>
    /// Gets or sets the author's custom delimited or standalone token runs and their styles, configured via
    /// <see cref="MarkdownStyledComponentExtensions.AddSpanStyle{T}(T, string, string?, UIMarkdownTextStyle)"/> or
    /// <see cref="MarkdownStyledComponentExtensions.AddTokenStyle"/>.
    /// </summary>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    IReadOnlyList<UIMarkdownSpanStyle>? SpanStyles { get; set; }
}

/// <summary>
/// Shared fluent styling methods for <see cref="IMarkdownStyledComponent"/> controls.
/// </summary>
public static class MarkdownStyledComponentExtensions
{
    /// <summary>
    /// Draws one of Markdown's own runs — <c>**strong**</c>, <c>*emphasis*</c>, … — in <paramref name="style"/>; styling the same mark again replaces it.
    /// </summary>
    public static T SetMarkStyle<T>(this T component, UIMarkdownMark mark, UIMarkdownTextStyle style)
        where T : IMarkdownStyledComponent
    {
        ArgumentNullException.ThrowIfNull(component);

        List<UIMarkdownMarkStyle> list = component.MarkStyles is { Count: > 0 } existing ? [.. existing] : [];
        MarkdownStyleList.SetMarkStyle(list, mark, style);
        component.MarkStyles = list;
        return component;
    }

    /// <summary>
    /// Draws the words from <paramref name="open"/> to the next <paramref name="close"/> in <paramref name="style"/>, the marks included.
    /// </summary>
    public static T AddSpanStyle<T>(this T component, string open, string? close, UIMarkdownTextStyle style)
        where T : IMarkdownStyledComponent
        => component.AddSpanStyle(new UIMarkdownSpanStyle { Open = open, Close = close ?? string.Empty, Style = style });

    /// <summary>
    /// Adds an author's own run; one opening mark opens one run only.
    /// </summary>
    public static T AddSpanStyle<T>(this T component, UIMarkdownSpanStyle span)
        where T : IMarkdownStyledComponent
    {
        ArgumentNullException.ThrowIfNull(component);

        List<UIMarkdownSpanStyle> list = component.SpanStyles is { Count: > 0 } existing ? [.. existing] : [];
        var ownerLabel = component is CodeInputComponent ? "Code input" : "Markdown display";
        MarkdownStyleList.AddSpanStyle(list, span, ownerLabel, component.Id);
        component.SpanStyles = list;
        return component;
    }

    /// <summary>
    /// Draws every occurrence of <paramref name="literal"/> outside code in <paramref name="style"/> — a standalone marker such as <c>&lt;START&gt;</c>.
    /// </summary>
    public static T AddTokenStyle<T>(this T component, string literal, UIMarkdownTextStyle style)
        where T : IMarkdownStyledComponent
        => component.AddSpanStyle(new UIMarkdownSpanStyle { Open = literal, Close = string.Empty, Style = style });
}
