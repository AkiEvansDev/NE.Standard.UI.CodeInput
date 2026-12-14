using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using NE.Standard.UI.Abstractions.Binding.Addresses;
using NE.Standard.UI.Abstractions.Binding.Properties;
using NE.Standard.UI.Abstractions.Identity;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Compiled.Models;
using NE.Standard.UI.Compiled.Views;
using NE.Standard.UI.Components.BuiltIns.Actions;
using NE.Standard.UI.Primitives.Constants;
using NE.Standard.UI.Primitives.Styling;
using NE.Standard.UI.Web.Abstractions.Html;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.Abstractions.Theming;
using NE.Standard.UI.Web.Renderers.Foundation;

namespace NE.Standard.UI.Web.CodeInput;

/// <summary>
/// Renders the code field: a highlighted layer with a transparent <c>&lt;textarea&gt;</c> laid over it so the browser's own
/// typing and selection do the work, a find/replace panel, and a status bar of two-way pickers.
/// </summary>
public sealed class CodeInputComponentRenderer : TextContentRendererBase
{
    /// <summary>On the root: the language id the text is highlighted in.</summary>
    public const string LanguageAttribute = "data-ui-code-language";

    /// <summary>On the root while the line-number gutter shows.</summary>
    public const string LineNumbersAttribute = "data-ui-code-line-numbers";

    /// <summary>On the root while long lines wrap.</summary>
    public const string WrapLinesAttribute = "data-ui-code-wrap";

    /// <summary>On the root while scrolling edges fade into the field's ground.</summary>
    public const string ScrollFadeAttribute = "data-ui-code-scroll-fade";

    /// <summary>On the root while the field offers find and replace.</summary>
    public const string SearchAttribute = "data-ui-code-search";

    /// <summary>On the root while the header find/replace toggle button is shown.</summary>
    public const string ShowSearchButtonAttribute = "data-ui-code-search-button";

    /// <summary>On the root and toggle button while the header find/replace toggle button is shown on fine-pointer desktop devices too.</summary>
    public const string ShowSearchButtonAlwaysAttribute = "data-ui-code-search-button-always";

    /// <summary>On the root when the search toggle is the sole control in <c>.ui-input__header-action</c>.</summary>
    public const string SearchOnlyHeaderAttribute = "data-ui-code-search-header";

    /// <summary>On the root when the search toggle is the sole system control after the header divider.</summary>
    public const string SearchOnlyTrailingAttribute = "data-ui-code-search-trailing";

    /// <summary>On the header search toggle button.</summary>
    public const string SearchToggleAttribute = "data-ui-code-search-toggle";

    /// <summary>On the root while the field supports multiple carets.</summary>
    public const string MultiCaretAttribute = "data-ui-code-multi-caret";

    /// <summary>On the root while the field offers completions.</summary>
    public const string CompletionsAttribute = "data-ui-code-completions";

    /// <summary>On the root: the address of a JSON file of completions, when one is set.</summary>
    public const string CompletionsSourceAttribute = "data-ui-code-completions-source";

    /// <summary>On the root: the inline completion items and trigger prefixes configured on the field, as JSON.</summary>
    public const string CompletionItemsAttribute = "data-ui-code-completion-items";

    /// <summary>On the root: the styles of Markdown's own runs and of the author's custom spans, as JSON.</summary>
    public const string StylesAttribute = "data-ui-code-styles";

    /// <summary>On the root while the status bar shows.</summary>
    public const string StatusBarAttribute = "data-ui-code-status";

    /// <summary>On the root while a Markdown field offers its format bar and keys.</summary>
    public const string FormatBarAttribute = "data-ui-code-format-bar";

    /// <summary>On the root while an <c>OnImageUpload</c> command takes the pictures pasted or dropped into a Markdown text.</summary>
    public const string ImagesAttribute = "data-ui-code-images";

    /// <summary>On the root: the picture types a paste or a drop takes, when <c>Accept</c> narrows them.</summary>
    public const string ImageAcceptAttribute = "data-ui-code-image-accept";

    /// <summary>On the root: the line ending the value arrived with, <c>lf</c> or <c>crlf</c>.</summary>
    public const string DetectedLineEndingAttribute = "data-ui-code-eol";

    /// <summary>On the root: the tab stop, in columns.</summary>
    public const string TabSizeVariable = "--ui-code-tab-size";

    /// <summary>On the root: how many text rows the field starts at.</summary>
    public const string RowsVariable = "--ui-code-rows";

    /// <summary>The value kind the textarea is read by: the chosen line ending put back into the text the browser normalized.</summary>
    public const string ValueKind = "code";

    public override string ComponentTypeKey => CodeInputComponent.ComponentTypeKey;

    protected override string ClassName => "ui-code-input";

    public override WebClipReach GetClipReach(CompiledView view, UIComponentId componentId)
    {
        ArgumentNullException.ThrowIfNull(view);

        var hasVisibility = view.State.TryGetValue(componentId, CodeInputComponent.SearchButtonVisibilityProperty, out CompiledUIPropertyValue? visibility)
            && (visibility.IsBind || visibility.Value is UICodeSearchButtonVisibility.Touch or UICodeSearchButtonVisibility.Always);
        var hasFlag = view.State.TryGetValue(componentId, CodeInputComponent.ShowSearchButtonProperty, out CompiledUIPropertyValue? showSearchButton)
            && (showSearchButton.IsBind || showSearchButton.Value is true);

        if ((hasVisibility || hasFlag)
            && (!view.State.TryGetValue(componentId, CodeInputComponent.SearchProperty, out CompiledUIPropertyValue? search) || search.IsBind || search.Value is not false))
        {
            return WebClipReach.Glyph;
        }

        return WebClipReach.None;
    }

    protected override void RenderComponent(WebRenderContext context, IHtmlElementBuilder root)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(root);

        RenderTooltip(context, root);

        RenderInputAppearance(context, root);
        RenderEditorSettings(context, root);
        var expandable = ReadRenderValue<bool?>(context, IExpandableInputComponent.ExpandableProperty, false) == true;
        Action<IHtmlElementBuilder>? expandButton = RenderExpandableInput(context, root, BuildExpandedAttributes(context));
        Action<IHtmlElementBuilder>? searchToggle = BuildSearchToggleAction(context, expandable);

        var hasHeaderAction = HasRegion(context, RegionNames.HeaderAction);
        var hasRenameTrigger = HasInputRenameTrigger(context);

        if (searchToggle is not null && expandButton is null)
        {
            if (!hasHeaderAction && !hasRenameTrigger)
                _ = root.Attribute(SearchOnlyHeaderAttribute);
            else
                _ = root.Attribute(SearchOnlyTrailingAttribute);
        }

        Action<IHtmlElementBuilder>? trailingHeaderAction = CombineHeaderActions(searchToggle, expandButton);

        void ConfigureHeader(IHtmlElementBuilder header)
        {
            RenderHeaderRename(context, header);
        }

        RenderInputHeader(context, root, titleCanGoInside: true, labelForId: null, trailingHeaderAction, actionsCanGoInside: true, ConfigureHeader);
        RenderField(context, root, trailingHeaderAction, ConfigureHeader);
        RenderValidationMessage(context, root);
    }

    private static readonly WebDomOperation[] HeaderRenamableOperations =
    [
        WebDomOperation.ToggleAttribute(WebAttributes.TextRenamable, condition: WebValueCondition.IsTrue),
        WebDomOperation.ToggleAttribute(WebAttributes.NoRowOpen, condition: WebValueCondition.IsTrue)
    ];

    private static readonly WebDomOperation[] HeaderRenamedTitleOperations = [WebDomOperation.Attribute(WebAttributes.TextRenamedTitle, converter: WebDomConverters.NonBlankText)];

    private static void RenderHeaderRename(WebRenderContext context, IHtmlElementBuilder header)
    {
        _ = RenderProperty<bool?>(context, header, IRenamableItemsComponent.RenamableProperty, static (element, renamable) =>
        {
            if (renamable == true)
            {
                _ = element
                    .Attribute(WebAttributes.TextRenamable, string.Empty)
                    .Attribute(WebAttributes.NoRowOpen, string.Empty);
            }
        }, HeaderRenamableOperations);

        _ = ResolveRenderValue(context, IRenamableComponent.RenamedTitleProperty, out string? renamedTitle, out CompiledUIBinding? binding);

        if (!string.IsNullOrWhiteSpace(renamedTitle)
            || binding is not null
            || context.Metadata.IsExposed(new UIPropertyAddress(context.Node.ComponentId, IRenamableComponent.RenamedTitleProperty)))
        {
            _ = header.Attribute(WebAttributes.ValueKind, WebValueKinds.TextTitle);
            _ = RenderProperty<string?>(context, header, IRenamableComponent.RenamedTitleProperty, static (element, value) =>
            {
                if (!string.IsNullOrWhiteSpace(value))
                    _ = element.Attribute(WebAttributes.TextRenamedTitle, value);
            }, HeaderRenamedTitleOperations);
        }
    }

    private static Action<IHtmlElementBuilder>? CombineHeaderActions(Action<IHtmlElementBuilder>? first, Action<IHtmlElementBuilder>? second)
        => (first, second) switch
        {
            (null, null) => null,
            (not null, null) => first,
            (null, not null) => second,
            (not null, not null) => action =>
            {
                first(action);
                second(action);
            }
        };

    private Action<IHtmlElementBuilder>? BuildSearchToggleAction(WebRenderContext context, bool expandable)
    {
        var searchAvailable = !IsSwitchedOff(context, CodeInputComponent.SearchProperty)
            || (expandable && ReadRenderValue<bool?>(context, CodeInputComponent.ExpandedSearchProperty, null) == true);

        if (!searchAvailable)
            return null;

        WebRenderValueKind visibilityKind = ResolveRenderValue(context, CodeInputComponent.SearchButtonVisibilityProperty, out UICodeSearchButtonVisibility? visibility, out _);
        WebRenderValueKind showKind = ResolveRenderValue(context, CodeInputComponent.ShowSearchButtonProperty, out bool? showButton, out _);
        UICodeSearchButtonVisibility effectiveVisibility = ResolveSearchButtonVisibility(visibility, showButton);
        var showInline = visibilityKind != WebRenderValueKind.Static || showKind != WebRenderValueKind.Static || effectiveVisibility != UICodeSearchButtonVisibility.Hidden;
        UICodeSearchButtonVisibility? expandedVisibility = ResolveExpandedSearchButtonVisibility(context);
        var showExpanded = expandable && expandedVisibility is UICodeSearchButtonVisibility.Touch or UICodeSearchButtonVisibility.Always;

        if (!showInline && !showExpanded)
            return null;

        var searchInitiallyOn = ReadRenderValue<bool?>(context, CodeInputComponent.SearchProperty, true) == true;
        var buttonInitiallyOn = effectiveVisibility != UICodeSearchButtonVisibility.Hidden;
        var initiallyVisible = searchInitiallyOn && buttonInitiallyOn;
        var initiallyAlways = effectiveVisibility == UICodeSearchButtonVisibility.Always;

        return parent => RenderSearchToggleButton(context, parent, initiallyVisible, initiallyAlways);
    }

    private static UICodeSearchButtonVisibility ResolveSearchButtonVisibility(UICodeSearchButtonVisibility? visibility, bool? showButton)
    {
        if (visibility is UICodeSearchButtonVisibility.Touch or UICodeSearchButtonVisibility.Always)
            return visibility.Value;

        if (showButton == true)
            return UICodeSearchButtonVisibility.Touch;

        return UICodeSearchButtonVisibility.Hidden;
    }

    private static UICodeSearchButtonVisibility? ResolveExpandedSearchButtonVisibility(WebRenderContext context)
    {
        if (ReadRenderValue<UICodeSearchButtonVisibility?>(context, CodeInputComponent.ExpandedSearchButtonVisibilityProperty, null) is UICodeSearchButtonVisibility visibility)
            return visibility;

        if (ReadRenderValue<bool?>(context, CodeInputComponent.ExpandedShowSearchButtonProperty, null) is bool showButton)
            return showButton ? UICodeSearchButtonVisibility.Touch : UICodeSearchButtonVisibility.Hidden;

        return null;
    }

    private void RenderSearchToggleButton(WebRenderContext context, IHtmlElementBuilder parent, bool initiallyVisible, bool initiallyAlways)
    {
        _ = parent.Element("button", button =>
        {
            _ = button.Class($"{ClassName}__search-toggle");
            _ = button.Class(WebClassNames.Button);
            _ = button.Class(WebClassNames.ButtonVariant(UIButtonVariant.Ghost));
            _ = button.Class(WebClassNames.ButtonSize(UISize.Small));
            _ = button.Attribute("type", "button");
            _ = button.Attribute(WebAttributes.TextIcon);
            _ = button.Attribute(WebAttributes.EventBoundary);
            _ = button.Attribute(SearchToggleAttribute);
            _ = button.Attribute("aria-pressed", "false");
            WebWords.Write(context, button, "aria-label", UICodeInputStrings.Find);
            WebWords.Write(context, button, WebAttributes.Tooltip, UICodeInputStrings.Find);

            if (initiallyAlways)
                _ = button.Attribute(ShowSearchButtonAlwaysAttribute);

            if (!initiallyVisible)
                _ = button.Attribute("hidden");
        });
    }

    private static Dictionary<string, bool>? BuildExpandedAttributes(WebRenderContext context)
    {
        Dictionary<string, bool>? expanded = null;

        AddExpandedAttribute(context, CodeInputComponent.ExpandedLineNumbersProperty, LineNumbersAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedWrapLinesProperty, WrapLinesAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedScrollFadeProperty, ScrollFadeAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedSearchProperty, SearchAttribute, ref expanded);

        if (ResolveExpandedSearchButtonVisibility(context) is UICodeSearchButtonVisibility visibility)
        {
            expanded ??= [];
            expanded[ShowSearchButtonAttribute] = visibility != UICodeSearchButtonVisibility.Hidden;
            expanded[ShowSearchButtonAlwaysAttribute] = visibility == UICodeSearchButtonVisibility.Always;
        }

        AddExpandedAttribute(context, CodeInputComponent.ExpandedMultiCaretProperty, MultiCaretAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedCompletionsProperty, CompletionsAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedStatusBarProperty, StatusBarAttribute, ref expanded);
        AddExpandedAttribute(context, CodeInputComponent.ExpandedFormatBarProperty, FormatBarAttribute, ref expanded);

        return expanded;
    }

    private static void AddExpandedAttribute(WebRenderContext context, UIProperty property, string attributeName, ref Dictionary<string, bool>? expanded)
    {
        if (ReadRenderValue<bool?>(context, property, null) is not bool flag)
            return;

        expanded ??= [];
        expanded[attributeName] = flag;
    }

    /// <summary>
    /// The flags and the row count the engine and stylesheet read off the root; the status bar's two-way settings live on their
    /// own elements and reach the root from there.
    /// </summary>
    private static void RenderEditorSettings(WebRenderContext context, IHtmlElementBuilder root)
    {
        RenderFlagAttribute(context, root, CodeInputComponent.LineNumbersProperty, LineNumbersAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.WrapLinesProperty, WrapLinesAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.ScrollFadeProperty, ScrollFadeAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.SearchProperty, SearchAttribute);
        RenderSearchButtonAttributes(context, root);
        RenderFlagAttribute(context, root, CodeInputComponent.MultiCaretProperty, MultiCaretAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.CompletionsProperty, CompletionsAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.StatusBarProperty, StatusBarAttribute);
        RenderFlagAttribute(context, root, CodeInputComponent.FormatBarProperty, FormatBarAttribute);

        // The URL a completion list loads its words from, lazily and only once it is needed; unset, the list still offers the
        // language's keywords and the document's own words.
        _ = RenderProperty<string?>(context, root, CodeInputComponent.CompletionsSourceProperty, static (target, value) =>
        {
            if (!string.IsNullOrWhiteSpace(value))
                _ = target.Attribute(CompletionsSourceAttribute, value.Trim());
        }, [WebDomOperation.Attribute(CompletionsSourceAttribute, converter: WebDomConverters.TrimmedText)]);

        _ = root.Attribute(DetectedLineEndingAttribute, DetectLineEnding(context));

        RenderImages(context, root);
        RenderStyles(context, root);
        RenderCompletionItems(context, root);

        _ = RenderProperty<int?>(context, root, CodeInputComponent.RowsProperty, static (target, value) =>
        {
            if (value is int rows and > 0)
                _ = target.Style(RowsVariable, rows.ToString(CultureInfo.InvariantCulture));
        }, [WebDomOperation.Style(RowsVariable, converter: WebDomConverters.PositiveCount)]);
    }

    private static readonly WebDomOperation[] SearchButtonVisibilityOperations =
    [
        WebDomOperation.Attribute(ShowSearchButtonAttribute, converter: "code-search-button"),
        WebDomOperation.Attribute(ShowSearchButtonAlwaysAttribute, converter: "code-search-button-always")
    ];

    private static void RenderSearchButtonAttributes(WebRenderContext context, IHtmlElementBuilder root)
    {
        WebRenderValueKind visibilityKind = ResolveRenderValue(context, CodeInputComponent.SearchButtonVisibilityProperty, out UICodeSearchButtonVisibility? visibility, out _);

        if (visibilityKind != WebRenderValueKind.Static)
        {
            _ = RenderProperty<UICodeSearchButtonVisibility?>(context, root, CodeInputComponent.SearchButtonVisibilityProperty, static (target, value) =>
            {
                if (value is UICodeSearchButtonVisibility.Touch or UICodeSearchButtonVisibility.Always)
                    _ = target.Attribute(ShowSearchButtonAttribute);

                if (value == UICodeSearchButtonVisibility.Always)
                    _ = target.Attribute(ShowSearchButtonAlwaysAttribute);
            }, SearchButtonVisibilityOperations);
            return;
        }

        WebRenderValueKind showKind = ResolveRenderValue(context, CodeInputComponent.ShowSearchButtonProperty, out bool? showButton, out _);

        if (showKind != WebRenderValueKind.Static)
        {
            RenderFlagAttribute(context, root, CodeInputComponent.ShowSearchButtonProperty, ShowSearchButtonAttribute);
            return;
        }

        UICodeSearchButtonVisibility effective = ResolveSearchButtonVisibility(visibility, showButton);

        if (effective != UICodeSearchButtonVisibility.Hidden)
            _ = root.Attribute(ShowSearchButtonAttribute);

        if (effective == UICodeSearchButtonVisibility.Always)
            _ = root.Attribute(ShowSearchButtonAlwaysAttribute);
    }

    /// <summary>The line break the value came with: the browser holds every break as LF, so only the render can tell.</summary>
    private static string DetectLineEnding(WebRenderContext context)
    {
        _ = ResolveRenderValue(context, IInputComponent.ValueProperty, out string? text, out _);

        return text?.Contains("\r\n", StringComparison.Ordinal) == true ? UICodeLineEndings.CrLf : UICodeLineEndings.Lf;
    }

    /// <summary>
    /// Pictures are taken only where a command answers them: the field keeps none itself. The size limit is the framework's file
    /// limit, which its upload refuses by in the browser.
    /// </summary>
    private static void RenderImages(WebRenderContext context, IHtmlElementBuilder root)
    {
        if (!context.ViewResolution.View.Events.TryGet(new CompiledUIEventAddress(context.Node.ComponentId, CodeInputEvents.ImageUpload), out _))
            return;

        _ = root.Attribute(ImagesAttribute);

        NativeInputRendererBase.RenderMaxFileSize(context, root);

        _ = RenderProperty<string?>(context, root, CodeInputComponent.AcceptProperty, static (target, value) =>
        {
            if (!string.IsNullOrWhiteSpace(value))
                _ = target.Attribute(ImageAcceptAttribute, value.Trim());
        }, [WebDomOperation.Attribute(ImageAcceptAttribute, converter: WebDomConverters.TrimmedText)]);
    }

    // Render-time only: the styles are how the field is built.
    private static void RenderStyles(WebRenderContext context, IHtmlElementBuilder root)
    {
        IReadOnlyList<UIMarkdownMarkStyle> marks = ReadRenderValue<IReadOnlyList<UIMarkdownMarkStyle>?>(context, CodeInputComponent.MarkStylesProperty, null) ?? [];
        IReadOnlyList<UIMarkdownSpanStyle> spans = ReadRenderValue<IReadOnlyList<UIMarkdownSpanStyle>?>(context, CodeInputComponent.SpanStylesProperty, null) ?? [];

        if (MarkdownDisplayComponentRenderer.SerializeStyles(marks, spans) is string json)
            _ = root.Attribute(StylesAttribute, json);
    }

    // Render-time only: the inline completions and triggers are sent once on the root and merged with CompletionsSource on the client.
    private static void RenderCompletionItems(WebRenderContext context, IHtmlElementBuilder root)
    {
        IReadOnlyList<UICodeCompletion> items = ReadRenderValue<IReadOnlyList<UICodeCompletion>?>(context, CodeInputComponent.CompletionItemsProperty, null) ?? [];
        IReadOnlyList<string> triggers = ReadRenderValue<IReadOnlyList<string>?>(context, CodeInputComponent.CompletionTriggersProperty, null) ?? [];

        if (items.Count == 0 && triggers.Count == 0)
            return;

        List<CompletionItemModel> itemModels = [with(items.Count)];

        for (var i = 0; i < items.Count; i++)
        {
            UICodeCompletion item = items[i];
            itemModels.Add(new CompletionItemModel(item.Label, item.InsertText, item.Detail, item.Kind));
        }

        _ = root.Attribute(CompletionItemsAttribute, JsonSerializer.Serialize(new CompletionsModel(itemModels, triggers), WebWireJson.Options));
    }

    private void RenderField(WebRenderContext context, IHtmlElementBuilder root, Action<IHtmlElementBuilder>? trailingHeaderAction, Action<IHtmlElementBuilder> configureHeader)
    {
        _ = root.Element("div", field =>
        {
            _ = field.Class($"{ClassName}__field");
            _ = field.Class(FieldBoxClassName);

            BorderStyleRenderer.RenderBorderStyle(context, field);
            RenderInputHeaderInside(context, root, field, labelForId: null, trailingHeaderAction, configureHeader);

            _ = field.Element("div", scroller =>
            {
                _ = scroller.Class($"{ClassName}__scroller");
                // What a scroll group scrolls, and the lines it keeps a Markdown display level with.
                _ = scroller.Attribute(WebAttributes.ScrollViewport);

                _ = scroller.Element("div", content =>
                {
                    _ = content.Class($"{ClassName}__content");

                    // The highlighted text; the client fills it and keeps it in step with the textarea.
                    _ = content.Element("pre", highlight =>
                    {
                        _ = highlight.Class($"{ClassName}__highlight");
                        _ = highlight.Attribute("aria-hidden", "true");
                        _ = highlight.Attribute(WebAttributes.ScrollLines);
                    });

                    _ = content.Element("textarea", textarea => RenderTextarea(context, root, textarea));
                });
            });

            var expandable = ReadRenderValue<bool?>(context, IExpandableInputComponent.ExpandableProperty, false) == true;

            // A part switched off for good is not drawn at all unless the expanded dialog turns it on: the two carry fifteen framework
            // components between them, most of a field's markup, and a read-only listing on a page of them paid for every one.
            if (!IsSwitchedOff(context, CodeInputComponent.SearchProperty) || (expandable && ReadRenderValue<bool?>(context, CodeInputComponent.ExpandedSearchProperty, null) == true))
                RenderSearchPanel(context, field);

            RenderStatusBar(context, root, field, !IsSwitchedOff(context, CodeInputComponent.StatusBarProperty) || (expandable && ReadRenderValue<bool?>(context, CodeInputComponent.ExpandedStatusBarProperty, null) == true));
        });
    }

    /// <summary>Whether a flag is a literal <see langword="false"/> no binding can turn back on.</summary>
    private static bool IsSwitchedOff(WebRenderContext context, UIProperty property)
        => ResolveRenderValue(context, property, out bool? value, out _) == WebRenderValueKind.Static && value == false;

    /// <summary>The status bar; without <paramref name="pickers"/>, only the hidden carriers, which still take the tab size and language to the root.</summary>
    private void RenderStatusBar(WebRenderContext context, IHtmlElementBuilder root, IHtmlElementBuilder field, bool pickers)
    {
        _ = field.Element("div", status =>
        {
            _ = status.Class($"{ClassName}__status");

            if (pickers)
            {
                _ = status.Element("span", position =>
                {
                    _ = position.Class($"{ClassName}__status-position");
                    _ = position.Attribute("data-ui-code-position");
                    WebWords.Write(context, position, null, CodeInputStrings.Position, new Dictionary<string, object?>(StringComparer.Ordinal) { ["line"] = 1, ["column"] = 1 });
                });
            }

            // The root's variable is what the stylesheet and the Tab key read.
            RenderStatusPicker(context, status, pickers, "data-ui-code-tab-size", UICodeInputRegions.TabSize, carrier =>
                _ = RenderProperty<int?>(context, carrier, CodeInputComponent.TabSizeProperty, (target, value) =>
                {
                    // Held to what the picker offers: a value pushed past it is drawn as the default, as the browser reads it.
                    var size = (value is int chosen and > 0 and <= UICodeInputStrings.MaxTabSize ? chosen : 4).ToString(CultureInfo.InvariantCulture);

                    _ = target.Attribute("value", size);
                    _ = root.Style(TabSizeVariable, size);
                }, [WebDomOperation.Property("value", converter: "code-tab-size"), WebDomOperation.Style(TabSizeVariable, target: "root", converter: "code-tab-size")]));

            RenderStatusPicker(context, status, pickers, "data-ui-code-encoding", UICodeInputRegions.Encoding, carrier =>
                _ = RenderProperty<string?>(context, carrier, CodeInputComponent.EncodingProperty, static (target, value) => _ = target.Attribute("value", string.IsNullOrWhiteSpace(value) ? UICodeEncodings.Utf8 : value), [WebDomOperation.Property("value", converter: "code-encoding")]));

            // Unset is the empty value, which a null push also lands on: the engine then shows the ending the text came with.
            RenderStatusPicker(context, status, pickers, "data-ui-code-line-ending", UICodeInputRegions.LineEnding, carrier =>
                _ = RenderProperty<string?>(context, carrier, CodeInputComponent.LineEndingProperty, static (target, value) => _ = target.Attribute("value", value ?? string.Empty), [WebDomOperation.Property("value")]));

            // The id as the author wrote it; the client looks it up case-insensitively and falls back to plain text for one it does not know.
            RenderStatusPicker(context, status, pickers, LanguageAttribute, UICodeInputRegions.Language, carrier =>
                _ = RenderProperty<string?>(context, carrier, CodeInputComponent.LanguageProperty, (target, value) =>
                {
                    var language = string.IsNullOrWhiteSpace(value) ? UICodeLanguages.PlainText : value.Trim();

                    _ = target.Attribute("value", language);
                    _ = root.Attribute(LanguageAttribute, language);
                }, [WebDomOperation.Property("value", converter: "code-language"), WebDomOperation.Attribute(LanguageAttribute, target: "root", converter: "code-language", convertsNull: true)]));
        });
    }

    /// <summary>One picker: the hidden input carrying the setting, and the framework's select that shows and offers it.</summary>
    private void RenderStatusPicker(WebRenderContext context, IHtmlElementBuilder status, bool withSelect, string attribute, string region, Action<IHtmlElementBuilder> renderCarrier)
        => _ = status.Element("span", picker =>
        {
            _ = picker.Class($"{ClassName}__status-picker");

            _ = picker.Element("input", carrier =>
            {
                _ = carrier.Attribute("type", "hidden");
                NativeInputRendererBase.RenderFieldName(context, carrier, region);
                _ = carrier.Attribute(attribute);
                renderCarrier(carrier);
            });

            // The engine writes the select's value from the carrier, its placeholder with the line ending the text came with, and
            // its read-only with the field's.
            if (withSelect)
                RenderRegion(context, picker, region, IInputComponent.ValueProperty, IPlaceholderInputComponent.PlaceholderProperty, IInputComponent.IsReadOnlyProperty);
        });

    private void RenderTextarea(WebRenderContext context, IHtmlElementBuilder root, IHtmlElementBuilder textarea)
    {
        _ = textarea.Class($"{ClassName}__text");
        _ = textarea.Attribute(WebAttributes.ValueHolder);
        // Read by the package's own reader, which puts the chosen line ending back into the text the browser holds as LF.
        _ = textarea.Attribute(WebAttributes.ValueKind, ValueKind);
        _ = textarea.Attribute("spellcheck", "false");
        _ = textarea.Attribute("autocomplete", "off");
        _ = textarea.Attribute("autocapitalize", "off");
        _ = textarea.Attribute("autocorrect", "off");

        // The text the reader edits is this textarea, so the caption names it rather than the root it stands in.
        RenderFieldLabel(context, textarea);

        NativeInputRendererBase.RenderDebounce(context, textarea);

        NativeInputRendererBase.RenderPlaceholder(context, textarea);
        // The browser's own limit on what the reader types and pastes; the server refuses a longer text however it was made.
        NativeInputRendererBase.RenderMaxLength(context, textarea);
        NativeInputRendererBase.RenderFormId(context, textarea);
        NativeInputRendererBase.RenderFieldName(context, textarea);
        NativeInputRendererBase.RenderIsReadOnly(context, root, textarea);

        _ = RenderProperty<string?>(context, textarea, IInputComponent.ValueProperty, static (target, value) =>
        {
            // The HTML parser drops one line break straight after <textarea>, so a text that opens with one is given a second.
            if (!string.IsNullOrEmpty(value))
                _ = target.Text(value[0] is '\n' or '\r' ? "\n" + value : value);
        }, [WebDomOperation.Property("value")]);
    }

    /// <summary>
    /// The find and replace panel, hidden until the client opens it: a find row, a replace row its chevron folds out, and a row of
    /// switches and the match count. Every part is a framework component in a region the engine finds by attribute.
    /// </summary>
    private void RenderSearchPanel(WebRenderContext context, IHtmlElementBuilder field)
    {
        _ = field.Element("div", panel =>
        {
            _ = panel.Class($"{ClassName}__search");
            _ = panel.Attribute("hidden");

            _ = panel.Element("div", row =>
            {
                _ = row.Class($"{ClassName}__search-row");

                // The chevron before the find field folds the replace row out, as Visual Studio's does.
                RenderSearchPart(context, row, "data-ui-code-toggle-replace", UICodeInputRegions.ToggleReplace);
                RenderSearchPart(context, row, "data-ui-code-find", UICodeInputRegions.Find);

                // Left and right, not up and down: the reader steps through the matches the way the text runs.
                RenderSearchPart(context, row, "data-ui-code-previous", UICodeInputRegions.Previous);
                RenderSearchPart(context, row, "data-ui-code-next", UICodeInputRegions.Next);
                RenderSearchPart(context, row, "data-ui-code-close", UICodeInputRegions.Close);
            });

            _ = panel.Element("div", row =>
            {
                _ = row.Class($"{ClassName}__search-row");
                _ = row.Class($"{ClassName}__search-row--replace");
                _ = row.Attribute("hidden");

                RenderSearchPart(context, row, "data-ui-code-replace", UICodeInputRegions.Replace);
                RenderSearchPart(context, row, "data-ui-code-replace-one", UICodeInputRegions.ReplaceOne);
                RenderSearchPart(context, row, "data-ui-code-replace-all", UICodeInputRegions.ReplaceAll);
            });

            _ = panel.Element("div", row =>
            {
                _ = row.Class($"{ClassName}__search-row");
                _ = row.Class($"{ClassName}__search-row--options");

                RenderSearchPart(context, row, "data-ui-code-match-case", UICodeInputRegions.MatchCase, ButtonComponent.PressedProperty);
                RenderSearchPart(context, row, "data-ui-code-whole-word", UICodeInputRegions.WholeWord, ButtonComponent.PressedProperty);
                RenderSearchPart(context, row, "data-ui-code-regex", UICodeInputRegions.Regex, ButtonComponent.PressedProperty);

                // Under the field, not beside it — the match count is the panel's widest text, and putting it in the find row would
                // widen every row.
                _ = row.Element("span", count =>
                {
                    _ = count.Class($"{ClassName}__search-count");
                    _ = count.Attribute("data-ui-code-count");
                    _ = count.Attribute("aria-live", "polite");
                });
            });
        });
    }

    private void RenderSearchPart(WebRenderContext context, IHtmlElementBuilder row, string attribute, string region, params UIProperty[] exposed)
        => _ = row.Element("span", part =>
        {
            _ = part.Class($"{ClassName}__search-part");
            _ = part.Attribute(attribute);
            RenderRegion(context, part, region, exposed);
        });

    private sealed record CompletionsModel(IReadOnlyList<CompletionItemModel> Items, IReadOnlyList<string> Triggers);

    private sealed record CompletionItemModel(string Label, string? Insert, string? Detail, string? Kind);
}
