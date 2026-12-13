namespace DemoApp.CodeInput;

/// <summary>
/// The two components side by side, joined by nothing but the controller's property: a Markdown editor on the left, the document it
/// holds rendered on the right as the reader types. Below a wide screen the rendering stands under the editor and the page scrolls:
/// side by side on a tablet each pane had some 270 pixels, too narrow for the document's lines, words or the field's status bar.
/// </summary>
internal sealed class MarkdownView : CodeInputDemoView, IUIViewDefinition
{
    public static string ViewKey => "codeinput.markdown";

    // The editor and the rendering scroll together, line against line.
    private const string DocumentScroll = "document";
    private const string DocumentEditorId = "markdown-document";

    // The editor's height when the rendering stands under it rather than beside it.
    private const double StackedEditorHeight = 420;

    protected override string Route => MarkdownRoute;

    protected override string Header => "code-demo.markdown.title";

    protected override string Description => "code-demo.markdown.description";

    protected override UIResponsive<UILayoutLength> ContentHeight => Filled(UILayoutLength.Auto());

    protected override DemoPage CreatePage()
        => Page(new ContainerComponent()
            .SetHeight(Filled(UILayoutLength.Auto()))
            .AddChild(new CodeInputComponent(DocumentEditorId)
                .SetIcon(MaterialIcons.Outlined(MaterialIcons.Markdown))
                .SetTitle("code-demo.markdown.document")
                .SetHelp("code-demo.markdown.document.help")
                .SetLanguage(UICodeLanguages.Markdown)
                .SetLineNumbers(false)
                .SetStatusBar(false)
                .SetWrapLines()
                .SetScrollFade()
                .SetTabSize(2)
                .SetHeaderAction(new ButtonComponent()
                    .SetVariant(UIButtonVariant.Ghost)
                    .SetSize(UISize.Small)
                    .SetIcon(MaterialIcons.Outlined(CopyIcon))
                    .SetTooltip("code-demo.copy")
                    .InteractOn(EventNames.Click, CopyToClipboardEffect.ValueOf(DocumentEditorId))
                )
                .SetExpandable(static expand => expand
                    .SetLineNumbers(true)
                    .SetStatusBar(true)
                    .SetSearch(true)
                    .SetShowSearchButton(true)
                    .SetAppearance(UIInputAppearance.Outline)
                )
                .BindValue<MarkdownController>(static c => c.Document, mode: UIBindingMode.TwoWay)
                .SetDebounceMilliseconds(300)
                // A picture pasted or dropped goes up, and the controller answers with where it keeps it.
                .OnImageUpload(nameof(MarkdownController.AddPictureAsync))
                .SetMaxFileSize(MarkdownPictures.MaxBytes)
                .SetScrollGroup(DocumentScroll)
                .SetHeight(Filled(UILayoutLength.Absolute(StackedEditorHeight)))
                .SetMargin(UIResponsive<UIThickness>.Create(UIThickness.Uniform(0), xl: UIThickness.All(0, 0, 12, 0)))
                .SetPlacement(1, 1, 24, 1, xl: UIGridPlacement.At(1, 1, 12, 1))
            )
            .AddChild(new ContainerComponent()
                .SetHeight(Filled(UILayoutLength.Auto()))
                .SetMargin(UIResponsive<UIThickness>.Create(UIThickness.All(0, 8, 0, 0), xl: UIThickness.All(12, 0, 0, 0)))
                .SetRow(1, UIGridUnit.Auto())
                .AddRow(UIGridUnit.Star())
                // A single line break drawn as one, as a chat draws it; off, CommonMark runs the handover's lines together.
                .AddChild(new SwitchComponent()
                    .SetTitle("code-demo.markdown.line-breaks")
                    .SetHelp("code-demo.markdown.line-breaks.help")
                    .BindValue<MarkdownController>(static c => c.LineBreaks, mode: UIBindingMode.TwoWay)
                    .SetVerticalAlignment(UIAlignment.Center)
                    .SetPlacement(1, 1, 14, 1)
                )
                // A reply streamed into the end of the document while the reader reads it.
                .AddChild(new ButtonComponent()
                    .SetVariant(UIButtonVariant.Ghost)
                    .SetSize(UISize.Small)
                    .SetTitle("code-demo.markdown.stream")
                    .SetTooltip("code-demo.markdown.stream.tooltip")
                    .BindEnabled<MarkdownController>(static c => c.CanStream)
                    .OnClick(nameof(MarkdownController.StreamReply))
                    .SetHorizontalAlignment(UIAlignment.End)
                    .SetPlacement(15, 1, 10, 1)
                )
                .AddChild(new ScrollContainerComponent()
                    .SetHeight(Filled(UILayoutLength.Auto()))
                    .SetPadding(UIResponsive<UIThickness>.Create(UIThickness.All(0, 16, 0, 0), xl: UIThickness.All(16, 4, 16, 16)))
                    .SetScrollFade(true)
                    .SetScrollGroup(DocumentScroll)
                    // The page's own styles: quoted words in the accent, slanted, and strong words in the primary colour.
                    .AddChild(new MarkdownDisplayComponent()
                        .SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { Color = UIThemeColor.Primary })
                        .AddSpanStyle("\"", "\"", new UIMarkdownTextStyle { Color = UIThemeColor.Accent, Italic = true })
                        .BindText<MarkdownController>(static c => c.Document)
                        .BindLineBreaks<MarkdownController>(static c => c.LineBreaks)
                    )
                    .SetPlacement(1, 2, 24, 1)
                )
                .SetPlacement(1, 2, 24, 1, xl: UIGridPlacement.At(13, 1, 12, 1))
            )
        );

    /// <summary>A part's height: the page's own side by side from a wide screen on, <paramref name="stacked"/> under it.</summary>
    private static UIResponsive<UILayoutLength> Filled(UILayoutLength stacked)
        => UIResponsive<UILayoutLength>.Create(stacked, xl: UILayoutLength.Fill());
}
