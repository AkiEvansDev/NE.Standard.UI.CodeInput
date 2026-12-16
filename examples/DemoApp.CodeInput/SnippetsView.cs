namespace DemoApp.CodeInput;

/// <summary>
/// Compact form code fields with client/server validation alongside read-only copyable CLI and Dark-theme code snippets.
/// </summary>
internal sealed class SnippetsView : CodeInputDemoView, IUIViewDefinition
{
    private const string WebhookFieldId = "snippet-webhook-json";
    private const string CliBlockId = "snippet-cli-install";
    private const string CSharpBlockId = "snippet-csharp-dark";

    private const string CliCommand = "dotnet add package NE.Standard.UI.CodeInput --version 1.0.0";

    private const string CSharpRegistration = """
        services.AddStandardRenderers();
        services.AddCodeInput();
        """;

    public static string ViewKey => "codeinput.snippets";

    protected override string Route => SnippetsRoute;

    protected override string Header => "code-demo.snippets.title";

    protected override string Description => "code-demo.snippets.description";

    protected override UIResponsive<UILayoutLength> ContentHeight => UILayoutLength.Auto();

    protected override DemoPage CreatePage()
        => Page(UILayout.Stack(20,
            UILayout.Columns(24,
                new CardComponent()
                    .SetSurface(UISurfaceStyle.Surface)
                    .SetContent(UILayout.Stack(14,
                        new CodeInputComponent(WebhookFieldId)
                            .SetAppearance(UIInputAppearance.Outline)
                            .SetTitle("code-demo.snippets.webhook")
                            .SetLanguage(UICodeLanguages.Json)
                            .SetTabSize(2)
                            .SetStatusBar(false)
                            .SetCompletions(true)
                            .SetCompletionsSource("/completions/csharp.json")
                            .SetHeight(UILayoutLength.Absolute(180))
                            .SetFormId(SnippetsController.FormId)
                            .Required("code-demo.snippets.webhook.required")
                            .BindValue<SnippetsController>(static c => c.WebhookJson, mode: UIBindingMode.OnSubmit)
                            .SetHeaderAction(new ButtonComponent()
                                .SetVariant(UIButtonVariant.Ghost)
                                .SetSize(UISize.Small)
                                .SetIcon(MaterialIcons.Outlined(CopyIcon))
                                .SetTooltip("code-demo.copy")
                                .InteractOn(EventNames.Click, CopyToClipboardEffect.ValueOf(WebhookFieldId))
                            )
                            .SetExpandable(),
                        new CodeInputComponent()
                            .SetAppearance(UIInputAppearance.Filled)
                            .SetTitle("code-demo.snippets.env")
                            .SetLanguage(UICodeLanguages.Bash)
                            .SetLineNumbers(false)
                            .SetStatusBar(false)
                            .SetHeight(UILayoutLength.Absolute(116))
                            .SetFormId(SnippetsController.FormId)
                            .BindValue<SnippetsController>(static c => c.EnvVariables, mode: UIBindingMode.OnSubmit),
                        UILayout.Row(8,
                            UIButtons.Primary("code-demo.snippets.validate")
                                .SetSubmitFormId(SnippetsController.FormId)
                                .OnClick(nameof(SnippetsController.ValidatePayload)),
                            UIButtons.Ghost("code-demo.snippets.reset")
                                .OnClick(nameof(SnippetsController.ResetDefaults))
                        ).SetWrap(true),
                        new TextComponent()
                            .BindTitle<SnippetsController>(static c => c.Status)
                            .SetTitleType(UITextAppearance.Caption)
                            .SetTitleWrap(true)
                    )),
                UILayout.Stack(16,
                    new CodeInputComponent(CliBlockId)
                        .SetAppearance(UIInputAppearance.Filled)
                        .SetTitle("code-demo.snippets.install")
                        .SetLanguage(UICodeLanguages.Bash)
                        .SetIsReadOnly(true)
                        .SetLineNumbers(false)
                        .SetStatusBar(false)
                        .SetWrapLines(true)
                        .SetValue(CliCommand)
                        .SetHeaderAction(new ButtonComponent()
                            .SetVariant(UIButtonVariant.Ghost)
                            .SetSize(UISize.Small)
                            .SetIcon(MaterialIcons.Outlined(CopyIcon))
                            .SetTooltip("code-demo.copy")
                            .InteractOn(EventNames.Click, CopyToClipboardEffect.ValueOf(CliBlockId))
                        ),
                    new SurfaceComponent()
                        .SetTheme(UIThemeMode.Dark)
                        .SetSurface(UISurfaceStyle.Background)
                        .SetPadding(UIThickness.Uniform(16))
                        .SetContent(new CodeInputComponent(CSharpBlockId)
                            .SetAppearance(UIInputAppearance.Outline)
                            .SetTitle("code-demo.snippets.dark")
                            .SetLanguage(UICodeLanguages.CSharp)
                            .SetIsReadOnly(true)
                            .SetStatusBar(false)
                            .SetHeight(UILayoutLength.Absolute(120))
                            .SetValue(CSharpRegistration)
                            .SetHeaderAction(new ButtonComponent()
                                .SetVariant(UIButtonVariant.Ghost)
                                .SetSize(UISize.Small)
                                .SetIcon(MaterialIcons.Outlined(CopyIcon))
                                .SetTooltip("code-demo.copy")
                                .InteractOn(EventNames.Click, CopyToClipboardEffect.ValueOf(CSharpBlockId))
                            )
                        )
                )
            )
        ));
}
