using System;
using System.Threading.Tasks;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Primitives.Styling;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A code field's appearance unset is filled, its registered default, and one set wins.
/// </summary>
public sealed class CodeInputAppearanceRenderTests
{
    private const string Route = "/appearance";

    [Fact]
    public async Task AnUnsetAppearanceIsFilled()
        => Assert.Contains("ui-input--filled", RenderedView.TagWith(await RenderAsync(), "data-ui-name=\"unset\""), StringComparison.Ordinal);

    [Fact]
    public async Task ASetAppearanceWins()
    {
        var root = RenderedView.TagWith(await RenderAsync(), "data-ui-name=\"outlined\"");

        Assert.Contains("ui-input--outline", root, StringComparison.Ordinal);
        Assert.DoesNotContain("ui-input--filled", root, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnExpandableCodeInputCarriesItsExpandedProfileAndKeepsDialogBarsInTheMarkup()
    {
        var html = await RenderAsync();
        var root = RenderedView.TagWith(html, "data-ui-name=\"expandable\"");
        var slice = html[html.IndexOf("data-ui-name=\"expandable\"", StringComparison.Ordinal)..];

        Assert.Contains("data-ui-field-expandable", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-field-expand-appearance=\"ui-input--outline\"", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-field-expand-attrs=\"", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-code-line-numbers", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-code-status", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-code-search", root, StringComparison.Ordinal);
        Assert.Contains("data-ui-field-expand", slice, StringComparison.Ordinal);
        Assert.Contains("ui-code-input__search", slice, StringComparison.Ordinal);
        Assert.Contains("ui-code-input__status-position", slice, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EveryFormControlCarriesAName()
    {
        var html = await RenderAsync();

        foreach (var marker in new[] { "<input ", "<textarea " })
        {
            for (var at = html.IndexOf(marker, StringComparison.Ordinal); at >= 0; at = html.IndexOf(marker, at + marker.Length, StringComparison.Ordinal))
                Assert.Contains(" name=\"ui-", RenderedView.FirstTag(html[at..]), StringComparison.Ordinal);
        }
    }

    private static Task<string> RenderAsync()
        => RenderedView.RenderRouteAsync<AppearanceWebStartup, AppearanceUIStartup>(Route, services: static services => _ = services.AddCodeInput());

    private sealed class AppearanceUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<AppearanceView, RenderedViewController>(Route);
    }

    private sealed class AppearanceWebStartup : WebStartupBase<AppearanceUIStartup>;

    private sealed class AppearanceView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.code-input.appearance";

        protected override IVisualComponent CreateContent()
            => new ContainerComponent()
                .AddChild(new CodeInputComponent("unset"))
                .AddChild(new CodeInputComponent("outlined").SetAppearance(UIInputAppearance.Outline))
                .AddChild(new CodeInputComponent("expandable")
                    .SetTitle("Prompt")
                    .SetLineNumbers(false)
                    .SetStatusBar(false)
                    .SetSearch(false)
                    .SetExpandable(expand => expand
                        .SetLineNumbers(true)
                        .SetStatusBar(true)
                        .SetSearch(true)
                        .SetWrapLines(true)
                        .SetAppearance(UIInputAppearance.Outline)
                    )
                );
    }
}
