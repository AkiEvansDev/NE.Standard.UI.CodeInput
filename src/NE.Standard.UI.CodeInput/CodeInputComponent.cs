using System;
using System.Collections.Generic;
using System.Globalization;
using NE.Standard.UI.Abstractions.Binding.Properties;
using NE.Standard.UI.Abstractions.Interaction;
using NE.Standard.UI.Abstractions.Styling;
using NE.Standard.UI.Authoring.BuiltIns;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Components.BuiltIns.Actions;
using NE.Standard.UI.Components.BuiltIns.Inputs;
using NE.Standard.UI.Components.BuiltIns.Models;
using NE.Standard.UI.Components.Foundation.Inputs;
using NE.Standard.UI.Primitives.Annotations;
using NE.Standard.UI.Primitives.Binding;
using NE.Standard.UI.Primitives.Constants;
using NE.Standard.UI.Primitives.Interaction;
using NE.Standard.UI.Primitives.Styling;

namespace NE.Standard.UI.CodeInput;

/// <summary>
/// A code editor: a monospaced multi-line field with syntax highlighting, line numbers, and find and replace in the browser.
/// </summary>
/// <remarks>
/// Its <c>Accept</c> and <c>MaxFileSize</c> weigh the pictures a paste or a drop takes — unset, any picture — and only a field with an
/// <c>OnImageUpload</c> command takes one.
/// </remarks>
[UIComponentPropertyBlock(typeof(IBorderedComponent))]
[UIComponentPropertyBlock(typeof(IFieldInputComponent))]
[UIComponentPropertyBlock(typeof(ICopyableInputComponent))]
[UIComponentPropertyBlock(typeof(IExpandableInputComponent))]
[UIComponentPropertyBlock(typeof(IPlaceholderInputComponent))]
[UIComponentPropertyBlock(typeof(IDebounceInputComponent))]
[UIComponentPropertyBlock(typeof(IFileAcceptComponent))]
[UIComponentPropertyBlock(typeof(ITextLengthComponent))]
[UIComponentPropertyBlock(typeof(IRenamableItemsComponent))]
[UIComponentPropertyBlock(typeof(IRenamableComponent))]
[UIComponentPropertyDefault(nameof(IFieldInputComponent.Appearance), nameof(DefaultAppearance))]
[UIComponentPropertyDefault(nameof(IFieldInputComponent.TitlePlacement), nameof(DefaultTitlePlacement))]
public abstract partial class CodeInputComponent<T> : InputComponentBase<T, string?>, IBorderedComponent, IFieldInputComponent, ICopyableInputComponent, IExpandableInputComponent, IPlaceholderInputComponent, IDebounceInputComponent, IFileAcceptComponent, ITextLengthComponent, IRenamableItemsComponent, IRenamableComponent, IFormSubmittingComponent, ICaretFieldComponent, IClientWriteCheckComponent
    where T : CodeInputComponent<T>, IUIComponentDefinition
{
    private const UIInputAppearance DefaultAppearance = UIInputAppearance.Filled;
    private const UIInputTitlePlacement DefaultTitlePlacement = UIInputTitlePlacement.Inside;

    private readonly List<UIMarkdownMarkStyle> _markStyles = [];
    private readonly List<UIMarkdownSpanStyle> _spanStyles = [];
    private readonly List<UICodeCompletion> _completionItems = [];
    private readonly List<string> _completionTriggers = [];

    protected CodeInputComponent(string? id = null) : base(id)
    {
        foreach (KeyValuePair<string, IVisualComponent> part in CreateParts())
            SetDefaultRegion(part.Key, part.Value);
    }

    private static Dictionary<string, IVisualComponent> CreateParts()
    {
        List<OptionItem> tabSizes = [];

        for (var size = 1; size <= UICodeInputStrings.MaxTabSize; size++)
            tabSizes.Add(Option(size.ToString(CultureInfo.InvariantCulture), UICodeInputStrings.Spaces(size)));

        return new Dictionary<string, IVisualComponent>(StringComparer.Ordinal)
        {
            [UICodeInputRegions.TabSize] = StatusPicker(UICodeInputStrings.Indentation, tabSizes),
            [UICodeInputRegions.Encoding] = StatusPicker(UICodeInputStrings.Encoding, Options(UICodeEncodings.All)),
            [UICodeInputRegions.LineEnding] = LineEndingPicker(),
            [UICodeInputRegions.Language] = StatusPicker(UICodeInputStrings.Language, Options(UICodeLanguages.All)),
            [UICodeInputRegions.Find] = SearchField(UICodeInputStrings.Find).SetSuffixIcon(UIGlyphs.Search),
            [UICodeInputRegions.Replace] = SearchField(UICodeInputStrings.Replace),
            [UICodeInputRegions.ToggleReplace] = SearchButton(UIGlyphs.ChevronRight, UICodeInputStrings.ToggleReplace),
            [UICodeInputRegions.Previous] = SearchButton(UIGlyphs.ChevronLeft, UICodeInputStrings.Previous),
            [UICodeInputRegions.Next] = SearchButton(UIGlyphs.ChevronRight, UICodeInputStrings.Next),
            [UICodeInputRegions.Close] = SearchButton(UIGlyphs.Close, UICodeInputStrings.Close),
            [UICodeInputRegions.ReplaceOne] = SearchButton(UIGlyphs.Replace, UICodeInputStrings.ReplaceOne),
            [UICodeInputRegions.ReplaceAll] = SearchButton(UIGlyphs.ReplaceAll, UICodeInputStrings.ReplaceAll),
            [UICodeInputRegions.MatchCase] = SearchSwitch("Aa", UICodeInputStrings.MatchCase),
            [UICodeInputRegions.WholeWord] = SearchSwitch("ab", UICodeInputStrings.WholeWord),
            [UICodeInputRegions.Regex] = SearchSwitch(".*", UICodeInputStrings.Regex)
        };
    }

    private static OptionItem Option(string id, string title, bool content = false)
        => new() { Id = id, Title = title, IsContent = content };

    // A listed name (`UTF-8`, `C#`) is content, prefixes or not; only the package's own words are looked up.
    private static List<OptionItem> Options(IReadOnlyList<KeyValuePair<string, string>> named)
    {
        List<OptionItem> options = [with(named.Count)];

        foreach (KeyValuePair<string, string> entry in named)
            options.Add(Option(entry.Key, entry.Value, content: !UICodeInputStrings.IsWord(entry.Value)));

        return options;
    }

    // `LF` and `CRLF` are names, and so is the placeholder the engine writes with the ending the text came with.
    private static SelectComponent LineEndingPicker()
        => StatusPicker(UICodeInputStrings.LineEnding, [Option(UICodeLineEndings.Lf, "LF", content: true), Option(UICodeLineEndings.CrLf, "CRLF", content: true)])
            .AsContent(IPlaceholderInputComponent.PlaceholderProperty);

    // Sized to its word, not a field, so it sits inline in the status bar; the popup opens from the right edge since bar items are right-aligned.
    // A combobox takes no name from its tooltip: the tooltip's word is its name to a screen reader too, as a search switch's.
    private static SelectComponent StatusPicker(string tooltip, IEnumerable<OptionItem> options)
        => new SelectComponent()
            .SetAppearance(UIInputAppearance.Ghost)
            .SetSize(UISize.Small)
            .SetShowChevron(false)
            .SetPopupPlacement(UIPopupPlacement.TopEnd)
            .SetMinWidth(UILayoutLength.Absolute(0))
            .SetOptions(options)
            .SetTooltip(tooltip)
            .SetAccessibleName(tooltip);

    // Filled: the find panel frames its fields, with no extra rule under them.
    private static TextInputComponent SearchField(string placeholder)
        => new TextInputComponent().SetSize(UISize.Small).SetAppearance(UIInputAppearance.Filled).SetPlaceholder(placeholder);

    private static ButtonComponent SearchButton(string icon, string tooltip)
        => new ButtonComponent()
            .SetVariant(UIButtonVariant.Ghost)
            .SetSize(UISize.Small)
            .SetIcon(icon)
            .SetTooltip(tooltip);

    // Its mark ("Aa", ".*") is content; the tooltip's word is its name to a screen reader too.
    private static ButtonComponent SearchSwitch(string title, string tooltip)
        => new ButtonComponent()
            .SetVariant(UIButtonVariant.Ghost)
            .SetSize(UISize.Small)
            .SetTitle(title)
            .AsContent(ITextBaseComponent.TitleProperty)
            .SetTooltip(tooltip)
            .SetAccessibleName(tooltip)
            .SetPressed(false);

    /// <summary>
    /// Gets or sets the highlighting language, by id — one of <see cref="UICodeLanguages"/> or a registered package id. Two-way: the
    /// status bar picker writes it back.
    /// </summary>
    [UIComponentProperty(BindingCapabilities = UIBindingCapabilities.SourceToTarget | UIBindingCapabilities.TargetToSource, DefaultBindingMode = UIBindingMode.TwoWay, DefaultValue = UICodeLanguages.PlainText)]
    public string? Language { get; set; }

    /// <summary>
    /// Gets or sets whether a line number stands beside every line.
    /// </summary>
    [UIComponentProperty(DefaultValue = true)]
    public bool? LineNumbers { get; set; }

    /// <summary>
    /// Gets or sets whether a long line wraps at the field's edge instead of scrolling sideways.
    /// </summary>
    [UIComponentProperty(DefaultValue = false)]
    public bool? WrapLines { get; set; }

    /// <summary>
    /// Gets or sets whether the editor softly fades its scrolling edges into its ground while content is scrolled beneath them; default false.
    /// </summary>
    [UIComponentProperty(DefaultValue = false)]
    public bool? ScrollFade { get; set; }

    /// <summary>
    /// Gets or sets whether the field offers find and replace (Ctrl+F, Ctrl+H).
    /// </summary>
    [UIComponentProperty(DefaultValue = true)]
    public bool? Search { get; set; }

    /// <summary>
    /// Gets or sets whether the header row includes a compact toggle button for the find/replace panel on touch and hoverless devices.
    /// </summary>
    [UIComponentProperty(DefaultValue = false, GenerateSetter = false)]
    public bool? ShowSearchButton { get; set; }

    /// <summary>
    /// Gets or sets which devices show the caption-row find/replace toggle button.
    /// </summary>
    [UIComponentProperty(DefaultValue = UICodeSearchButtonVisibility.Hidden, GenerateSetter = false)]
    public UICodeSearchButtonVisibility? SearchButtonVisibility { get; set; }

    /// <summary>
    /// Gets or sets whether the field takes more than one caret; the keys are the package README's, under "Several carets".
    /// </summary>
    [UIComponentProperty(DefaultValue = true)]
    public bool? MultiCaret { get; set; }

    /// <summary>
    /// Gets or sets whether the field offers completions (Ctrl+Space, or while typing).
    /// </summary>
    /// <remarks>
    /// Words come from <see cref="CompletionItems"/>, <see cref="CompletionsSource"/>, script registrations, the language's keywords
    /// and the document; the field ships none of its own.
    /// </remarks>
    [UIComponentProperty(DefaultValue = true)]
    public bool? Completions { get; set; }

    /// <summary>
    /// Gets or sets the URL of a JSON file listing the completion items and their trigger characters, loaded once and cached for the
    /// page. See the package README for the JSON shape.
    /// </summary>
    [UIComponentProperty(DefaultValue = null)]
    public string? CompletionsSource { get; set; }

    /// <summary>
    /// Gets the inline completion items offered by the field, added by <see cref="AddCompletion(UICodeCompletion)"/> or
    /// <see cref="SetCompletionItems"/>.
    /// </summary>
    /// <remarks>Render-time only: the items are sent with the field and merged with <see cref="CompletionsSource"/> on the client.</remarks>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    public IReadOnlyList<UICodeCompletion> CompletionItems => _completionItems;

    /// <summary>
    /// Gets the characters or prefixes (such as <c>"."</c> or <c>"{{"</c>) that open the completion list as soon as they are typed,
    /// set by <see cref="SetCompletionTriggers(IEnumerable{string})"/>.
    /// </summary>
    /// <remarks>Render-time only, as <see cref="CompletionItems"/>.</remarks>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    public IReadOnlyList<string> CompletionTriggers => _completionTriggers;

    /// <summary>
    /// Gets the styles Markdown's own runs are drawn in when the field highlights Markdown, set by <see cref="SetMarkStyle"/>.
    /// </summary>
    /// <remarks>Render-time only: the styles are how the field is built.</remarks>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    public IReadOnlyList<UIMarkdownMarkStyle> MarkStyles => _markStyles;

    /// <summary>
    /// Gets the author's own runs and their styles, added by <see cref="AddSpanStyle(string, string?, UIMarkdownTextStyle)"/> or
    /// <see cref="AddTokenStyle"/>.
    /// </summary>
    /// <remarks>Render-time only, as <see cref="MarkStyles"/>.</remarks>
    [UIComponentProperty(IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    public IReadOnlyList<UIMarkdownSpanStyle> SpanStyles => _spanStyles;

    /// <summary>
    /// Gets or sets how many spaces a tab stop is, and what the Tab key inserts. Two-way: the status bar's picker writes the choice back.
    /// </summary>
    [UIComponentProperty(BindingCapabilities = UIBindingCapabilities.SourceToTarget | UIBindingCapabilities.TargetToSource, DefaultBindingMode = UIBindingMode.TwoWay, DefaultValue = 4, GenerateSetter = false)]
    public int? TabSize { get; set; }

    /// <summary>
    /// Gets or sets whether the status bar is drawn, showing the caret position, tab size, encoding, line ending and language, each
    /// a picker where there is a choice.
    /// </summary>
    [UIComponentProperty(DefaultValue = true)]
    public bool? StatusBar { get; set; }

    /// <summary>
    /// Gets or sets whether a Markdown field offers its format bar — bold, italic, strikethrough, code, a link, a heading, a list —
    /// over a selection the mouse makes, and the keys that do the same (Ctrl+B, Ctrl+I, Ctrl+K, Alt+F10 to the bar).
    /// </summary>
    /// <remarks>Only a Markdown field that takes edits has one: another language, a read-only or a disabled field never shows it.</remarks>
    [UIComponentProperty(DefaultValue = true)]
    public bool? FormatBar { get; set; }

    /// <summary>
    /// Gets or sets the encoding the application writes the text out as — one of <see cref="UICodeEncodings"/>.
    /// </summary>
    /// <remarks>The field only holds text: the browser ignores this value, and the status bar offers the choice.</remarks>
    [UIComponentProperty(BindingCapabilities = UIBindingCapabilities.SourceToTarget | UIBindingCapabilities.TargetToSource, DefaultBindingMode = UIBindingMode.TwoWay, DefaultValue = UICodeEncodings.Utf8)]
    public string? Encoding { get; set; }

    /// <summary>Gets or sets the line break used for the value — one of <see cref="UICodeLineEndings"/>.</summary>
    /// <remarks>Unset, the field preserves the text's own line breaks; choosing one in the status bar converts the text immediately.</remarks>
    [UIComponentProperty(BindingCapabilities = UIBindingCapabilities.SourceToTarget | UIBindingCapabilities.TargetToSource, DefaultBindingMode = UIBindingMode.TwoWay, DefaultValue = null)]
    public string? LineEnding { get; set; }

    /// <summary>
    /// Gets or sets the number of visible text rows the field starts at.
    /// </summary>
    [UIComponentProperty(DefaultValue = 12, GenerateSetter = false)]
    public int? Rows { get; set; }

    /// <summary>Gets or sets whether line numbers are shown while expanded in the modal dialog; unset, keeps <see cref="LineNumbers"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedLineNumbers { get; set; }

    /// <summary>Gets or sets whether long lines wrap while expanded in the modal dialog; unset, keeps <see cref="WrapLines"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedWrapLines { get; set; }

    /// <summary>Gets or sets whether scrolling edges fade while expanded in the modal dialog; unset, keeps <see cref="ScrollFade"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedScrollFade { get; set; }

    /// <summary>Gets or sets whether find and replace is offered while expanded in the modal dialog; unset, keeps <see cref="Search"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedSearch { get; set; }

    /// <summary>Gets or sets whether the header search toggle button is shown while expanded in the modal dialog; unset, keeps <see cref="ShowSearchButton"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedShowSearchButton { get; set; }

    /// <summary>Gets or sets which devices show the header search toggle button while expanded in the modal dialog; unset, keeps <see cref="SearchButtonVisibility"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public UICodeSearchButtonVisibility? ExpandedSearchButtonVisibility { get; set; }

    /// <summary>Gets or sets whether multiple carets are enabled while expanded in the modal dialog; unset, keeps <see cref="MultiCaret"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedMultiCaret { get; set; }

    /// <summary>Gets or sets whether completions are offered while expanded in the modal dialog; unset, keeps <see cref="Completions"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedCompletions { get; set; }

    /// <summary>Gets or sets whether the status bar is shown while expanded in the modal dialog; unset, keeps <see cref="StatusBar"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedStatusBar { get; set; }

    /// <summary>Gets or sets whether the Markdown format bar is offered while expanded in the modal dialog; unset, keeps <see cref="FormatBar"/>.</summary>
    [UIComponentProperty(IsBindable = false, DefaultValue = null, GenerateSetter = false)]
    public bool? ExpandedFormatBar { get; set; }

    /// <inheritdoc/>
    /// <remarks>
    /// What the status bar offers: a tab stop of one to <see cref="UICodeInputStrings.MaxTabSize"/> spaces, a listed encoding and
    /// language, LF or CRLF (or none, the value's own). Render-time only.
    /// </remarks>
    [UIComponentProperty(Contract = typeof(IClientWriteCheckComponent), IsBindable = false, GenerateSetter = false, DefaultValue = null)]
    public UIClientWriteCheck? ClientWriteCheck => CodeInputWriteCheck.Instance;

    /// <summary>
    /// Sets how many spaces a tab stop is, from one to <see cref="UICodeInputStrings.MaxTabSize"/>.
    /// </summary>
    public T SetTabSize(int tabSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(tabSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tabSize, UICodeInputStrings.MaxTabSize);

        TabSize = tabSize;
        return Self;
    }

    /// <summary>
    /// Sets the number of visible text rows the field starts at.
    /// </summary>
    public T SetRows(int rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);

        Rows = rows;
        return Self;
    }

    /// <summary>
    /// Shows the compact find/replace toggle button in the header row on touch and hoverless devices.
    /// </summary>
    public T SetShowSearchButton()
        => SetShowSearchButton(UICodeSearchButtonVisibility.Touch);

    /// <summary>Sets <see cref="ShowSearchButton"/>.</summary>
    public T SetShowSearchButton(bool? value)
    {
        RemoveNonOptionalBinding(ShowSearchButtonProperty);
        RemoveNonOptionalBinding(SearchButtonVisibilityProperty);
        ShowSearchButton = value;
        SearchButtonVisibility = value switch
        {
            true => UICodeSearchButtonVisibility.Touch,
            false => UICodeSearchButtonVisibility.Hidden,
            null => null
        };
        return Self;
    }

    /// <summary>Sets when the header find/replace toggle button is shown (<see cref="UICodeSearchButtonVisibility"/>).</summary>
    public T SetShowSearchButton(UICodeSearchButtonVisibility visibility)
    {
        RemoveNonOptionalBinding(ShowSearchButtonProperty);
        RemoveNonOptionalBinding(SearchButtonVisibilityProperty);
        ShowSearchButton = visibility != UICodeSearchButtonVisibility.Hidden;
        SearchButtonVisibility = visibility;
        return Self;
    }

    /// <summary>Sets <see cref="SearchButtonVisibility"/>.</summary>
    public T SetSearchButtonVisibility(UICodeSearchButtonVisibility? value)
    {
        RemoveNonOptionalBinding(ShowSearchButtonProperty);
        RemoveNonOptionalBinding(SearchButtonVisibilityProperty);
        SearchButtonVisibility = value;
        ShowSearchButton = value switch
        {
            UICodeSearchButtonVisibility.Touch or UICodeSearchButtonVisibility.Always => true,
            UICodeSearchButtonVisibility.Hidden => false,
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown search button visibility.")
        };
        return Self;
    }

    /// <summary>
    /// Wraps long lines at the field's edge.
    /// </summary>
    public T SetWrapLines()
        => SetWrapLines(true);

    /// <summary>
    /// Softly fades the editor's scrolling edges into its ground while content is scrolled beneath them.
    /// </summary>
    public T SetScrollFade()
        => SetScrollFade(true);

    /// <summary>
    /// Enables or disables opening the editor in a full-height modal dialog.
    /// </summary>
    public T SetExpandable(bool expandable)
    {
        Expandable = expandable;
        return Self;
    }

    /// <summary>
    /// Enables opening the editor in a full-height modal dialog and optionally configures its expanded settings independently of the inline field.
    /// </summary>
    public T SetExpandable(Action<UIExpandedCodeInputBuilder>? configure = null)
    {
        Expandable = true;

        if (configure is not null)
            configure(UIExpandedCodeInputBuilder.Create(this));

        return Self;
    }

    /// <summary>
    /// Draws one of Markdown's own runs — <c>**strong**</c>, <c>*emphasis*</c>, … — in a style; a mark styled again takes the new one.
    /// </summary>
    public T SetMarkStyle(UIMarkdownMark mark, UIMarkdownTextStyle style)
    {
        MarkdownStyleList.SetMarkStyle(_markStyles, mark, style);
        return Self;
    }

    /// <summary>
    /// Draws the words from <paramref name="open"/> to the next <paramref name="close"/> on a line in a style, the marks included —
    /// <c>AddSpanStyle("\"", "\"", style)</c> for quoted speech, or an empty <paramref name="close"/> for a standalone token.
    /// An opening mark with a closing mark that is never reached on the line styles nothing.
    /// </summary>
    public T AddSpanStyle(string open, string? close, UIMarkdownTextStyle style)
        => AddSpanStyle(new UIMarkdownSpanStyle { Open = open, Close = close ?? string.Empty, Style = style });

    /// <summary>
    /// Adds an author's own run as it stands; one opening mark opens one run only.
    /// </summary>
    public T AddSpanStyle(UIMarkdownSpanStyle span)
    {
        MarkdownStyleList.AddSpanStyle(_spanStyles, span, "Code input", Id);
        return Self;
    }

    /// <summary>
    /// Draws every occurrence of <paramref name="literal"/> outside code in <paramref name="style"/> — a standalone marker such as
    /// <c>&lt;START&gt;</c>.
    /// </summary>
    public T AddTokenStyle(string literal, UIMarkdownTextStyle style)
        => AddSpanStyle(new UIMarkdownSpanStyle { Open = literal, Close = string.Empty, Style = style });

    /// <summary>
    /// Adds an inline completion item offered by the field.
    /// </summary>
    public T AddCompletion(string label, string? insertText = null, string? detail = null, string? kind = null)
        => AddCompletion(new UICodeCompletion(label, insertText, detail, kind));

    /// <summary>
    /// Adds an inline completion item offered by the field.
    /// </summary>
    public T AddCompletion(UICodeCompletion completion)
    {
        ArgumentNullException.ThrowIfNull(completion);
        ArgumentException.ThrowIfNullOrWhiteSpace(completion.Label);

        _completionItems.Add(completion);
        return Self;
    }

    /// <summary>
    /// Replaces the field's inline completion items with <paramref name="items"/>.
    /// </summary>
    public T SetCompletionItems(IEnumerable<UICodeCompletion> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _completionItems.Clear();

        foreach (UICodeCompletion item in items)
            _ = AddCompletion(item);

        return Self;
    }

    /// <summary>
    /// Sets the characters or prefixes (such as <c>"."</c> or <c>"{{"</c>) that open the completion list as soon as they are typed.
    /// </summary>
    public T SetCompletionTriggers(params string[] triggers)
        => SetCompletionTriggers((IEnumerable<string>)triggers);

    /// <summary>
    /// Sets the characters or prefixes (such as <c>"."</c> or <c>"{{"</c>) that open the completion list as soon as they are typed.
    /// </summary>
    public T SetCompletionTriggers(IEnumerable<string> triggers)
    {
        ArgumentNullException.ThrowIfNull(triggers);

        _completionTriggers.Clear();

        foreach (var trigger in triggers)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(trigger);

            if (!_completionTriggers.Contains(trigger))
                _completionTriggers.Add(trigger);
        }

        return Self;
    }

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back.
    /// </summary>
    public T OnRename(string command)
        => OnRename(command, []);

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back, with UI action arguments.
    /// </summary>
    public T OnRename(string command, params KeyValuePair<string, UIActionArgument>[] arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        ArgumentNullException.ThrowIfNull(arguments);

        return On(EventNames.Rename, command, arguments);
    }

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back, with literal argument values.
    /// </summary>
    public T OnRenameLiteral(string command, params KeyValuePair<string, object?>[] arguments)
        => OnRename(command, UIActionArgument.Literals(arguments));

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back, passing the enclosing row's item as an argument.
    /// </summary>
    public T OnRenameWithItem(string command, string argumentName = "item")
        => OnRename(command, UIAction.ArgCurrentItem(argumentName));

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back, passing the enclosing row's key as an argument.
    /// </summary>
    public T OnRenameWithItemKey(string command, string argumentName = "id")
        => OnRename(command, UIAction.ArgCurrentItemKey(argumentName));

    /// <summary>
    /// Registers a command invoked after an inline rename wrote the code field's new title back, with an argument derived from the specified <paramref name="argumentKind"/>.
    /// </summary>
    public T OnRenameWith(string command, string argumentName, UIActionArgumentKind argumentKind)
        => OnRename(command, UIAction.ArgCurrent(argumentKind, argumentName));

    /// <summary>Its save submits its form, so an <c>OnSubmit</c> value goes before the command (<c>code-input.ts</c> registers it so).</summary>
    public bool SubmitsForm(string eventName)
        => eventName == CodeInputEvents.Save;

    /// <summary>An inside header stands inside the box itself; only an explicit <see cref="UIInputTitlePlacement.Top"/> puts a caption row above it.</summary>
    public override UISize? CaptionRowBox(UIResponsiveTier tier)
        => TitlePlacement == UIInputTitlePlacement.Top
            ? InputCaptionRow.Box(this, tier, honoursInside: false)
                ?? (Renamable == true || HasNonOptionalBinding(RenamableProperty)
                    || (Search != false && (SearchButtonVisibility == UICodeSearchButtonVisibility.Always || HasNonOptionalBinding(SearchButtonVisibilityProperty)))
                    ? Size?.Resolve(tier) ?? UISize.Medium
                    : null)
            : null;
}

/// <summary>
/// A code editor: a monospaced multi-line field with syntax highlighting, line numbers, and find and replace in the browser.
/// </summary>
public sealed class CodeInputComponent(string? id = null) : CodeInputComponent<CodeInputComponent>(id), IUIComponentDefinition
{
    /// <inheritdoc/>
    public static string ComponentTypeKey => "codeinput.input.code";
}

/// <summary>
/// Configures how a <see cref="CodeInputComponent"/> presents itself when expanded into a full-height modal dialog.
/// </summary>
public sealed class UIExpandedCodeInputBuilder : IUIExpandedFieldBuilder<UIExpandedCodeInputBuilder>
{
    private readonly CodeInputTarget _target;

    private UIExpandedCodeInputBuilder(
        IExpandableInputComponent expandable,
        Action<bool> setLineNumbers,
        Action<bool> setWrapLines,
        Action<bool> setScrollFade,
        Action<bool> setSearch,
        Action<UICodeSearchButtonVisibility> setShowSearchButton,
        Action<bool> setMultiCaret,
        Action<bool> setCompletions,
        Action<bool> setStatusBar,
        Action<bool> setFormatBar)
    {
        _target = new CodeInputTarget(expandable, setLineNumbers, setWrapLines, setScrollFade, setSearch, setShowSearchButton, setMultiCaret, setCompletions, setStatusBar, setFormatBar);
    }

    internal static UIExpandedCodeInputBuilder Create<T>(CodeInputComponent<T> target)
        where T : CodeInputComponent<T>, IUIComponentDefinition
        => new(
            target,
            value => target.ExpandedLineNumbers = value,
            value => target.ExpandedWrapLines = value,
            value => target.ExpandedScrollFade = value,
            value => target.ExpandedSearch = value,
            visibility =>
            {
                target.ExpandedShowSearchButton = visibility != UICodeSearchButtonVisibility.Hidden;
                target.ExpandedSearchButtonVisibility = visibility;
            },
            value => target.ExpandedMultiCaret = value,
            value => target.ExpandedCompletions = value,
            value => target.ExpandedStatusBar = value,
            value => target.ExpandedFormatBar = value);

    /// <inheritdoc/>
    public UIExpandedCodeInputBuilder SetShowButton(bool showButton = true)
    {
        _target.Expandable.ShowExpandButton = showButton;
        return this;
    }

    /// <inheritdoc/>
    public UIExpandedCodeInputBuilder SetWidth(UILayoutLength width)
    {
        _target.Expandable.ExpandedWidth = width;
        return this;
    }

    /// <inheritdoc/>
    public UIExpandedCodeInputBuilder SetWidth(UIResponsive<UILayoutLength> width)
    {
        _target.Expandable.ExpandedWidth = width;
        return this;
    }

    /// <inheritdoc/>
    public UIExpandedCodeInputBuilder SetAppearance(UIInputAppearance appearance)
    {
        _target.Expandable.ExpandedAppearance = appearance;
        return this;
    }

    /// <summary>Sets whether line numbers stand beside every line while expanded.</summary>
    public UIExpandedCodeInputBuilder SetLineNumbers(bool lineNumbers = true)
    {
        _target.SetLineNumbers(lineNumbers);
        return this;
    }

    /// <summary>Sets whether long lines wrap at the field's edge while expanded.</summary>
    public UIExpandedCodeInputBuilder SetWrapLines(bool wrapLines = true)
    {
        _target.SetWrapLines(wrapLines);
        return this;
    }

    /// <summary>Sets whether scrolling edges fade into the field's ground while expanded.</summary>
    public UIExpandedCodeInputBuilder SetScrollFade(bool scrollFade = true)
    {
        _target.SetScrollFade(scrollFade);
        return this;
    }

    /// <summary>Sets whether find and replace (Ctrl+F, Ctrl+H) is offered while expanded.</summary>
    public UIExpandedCodeInputBuilder SetSearch(bool search = true)
    {
        _target.SetSearch(search);
        return this;
    }

    /// <summary>Sets whether the header find/replace toggle button is shown on touch and hoverless devices while expanded.</summary>
    public UIExpandedCodeInputBuilder SetShowSearchButton(bool showSearchButton = true)
        => SetShowSearchButton(showSearchButton ? UICodeSearchButtonVisibility.Touch : UICodeSearchButtonVisibility.Hidden);

    /// <summary>Sets which devices show the header find/replace toggle button while expanded.</summary>
    public UIExpandedCodeInputBuilder SetShowSearchButton(UICodeSearchButtonVisibility visibility)
    {
        _target.SetShowSearchButton(visibility);
        return this;
    }

    /// <summary>Sets whether multiple carets are enabled while expanded.</summary>
    public UIExpandedCodeInputBuilder SetMultiCaret(bool multiCaret = true)
    {
        _target.SetMultiCaret(multiCaret);
        return this;
    }

    /// <summary>Sets whether completions are offered while expanded.</summary>
    public UIExpandedCodeInputBuilder SetCompletions(bool completions = true)
    {
        _target.SetCompletions(completions);
        return this;
    }

    /// <summary>Sets whether the status bar is drawn while expanded.</summary>
    public UIExpandedCodeInputBuilder SetStatusBar(bool statusBar = true)
    {
        _target.SetStatusBar(statusBar);
        return this;
    }

    /// <summary>Sets whether the Markdown format bar is offered while expanded.</summary>
    public UIExpandedCodeInputBuilder SetFormatBar(bool formatBar = true)
    {
        _target.SetFormatBar(formatBar);
        return this;
    }

    private sealed record CodeInputTarget(
        IExpandableInputComponent Expandable,
        Action<bool> SetLineNumbers,
        Action<bool> SetWrapLines,
        Action<bool> SetScrollFade,
        Action<bool> SetSearch,
        Action<UICodeSearchButtonVisibility> SetShowSearchButton,
        Action<bool> SetMultiCaret,
        Action<bool> SetCompletions,
        Action<bool> SetStatusBar,
        Action<bool> SetFormatBar);
}

/// <summary>The status bar's offer, which the page's writes to a code field's settings are held to.</summary>
internal sealed class CodeInputWriteCheck : UIClientWriteCheck
{
    public static CodeInputWriteCheck Instance { get; } = new();

    /// <inheritdoc/>
    public override bool Accepts(UIProperty property, object? value)
    {
        if (property == CodeInputComponent.TabSizeProperty)
            return value is int and >= 1 and <= UICodeInputStrings.MaxTabSize;

        if (property == CodeInputComponent.EncodingProperty)
            return value is string encoding && IsListed(UICodeEncodings.All, encoding);

        // Unset is a line ending's own choice: the value keeps the line break it came with.
        if (property == CodeInputComponent.LineEndingProperty)
            return value is null or UICodeLineEndings.Lf or UICodeLineEndings.CrLf;

        // Every language the registry lists, shipped or registered, as the status bar lists them.
        if (property == CodeInputComponent.LanguageProperty)
            return value is string language && IsListed(UICodeLanguages.All, language);

        return true;
    }

    private static bool IsListed(IReadOnlyList<KeyValuePair<string, string>> listed, string id)
    {
        foreach (KeyValuePair<string, string> entry in listed)
        {
            if (string.Equals(entry.Key, id, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
