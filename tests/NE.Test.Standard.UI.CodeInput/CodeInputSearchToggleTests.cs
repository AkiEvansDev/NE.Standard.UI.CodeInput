using System;
using System.Threading.Tasks;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Controllers;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// Header find/replace toggle visibility on <see cref="CodeInputComponent"/>: opt-in via <c>SetSearchButtonVisibility</c> inline or on
/// <c>SetExpandable</c>, placed before the expand action in the caption row with glyph clip reach reserved.
/// </summary>
public sealed class CodeInputSearchToggleTests
{
    private const string Route = "/search-toggle";

    [Fact]
    public async Task SearchToggleIsOptInAndSitsBeforeExpandInHeaderAction()
    {
        var html = await RenderedView.RenderRouteAsync<SearchToggleWebStartup, SearchToggleUIStartup>(Route, services: static services => _ = services.AddCodeInput());

        var plain = ComponentHtml(html, "plain");
        Assert.Contains("ui-input--filled", plain, StringComparison.Ordinal);
        Assert.Contains("ui-input--title-inside", plain, StringComparison.Ordinal);
        Assert.DoesNotContain(CodeInputComponentRenderer.ShowSearchButtonAttribute, plain, StringComparison.Ordinal);
        Assert.DoesNotContain(CodeInputComponentRenderer.SearchToggleAttribute, plain, StringComparison.Ordinal);

        var shownHost = TagContainingElement(html, "shown-host");
        Assert.Contains("data-ui-clip-reach=\"glyph\"", shownHost, StringComparison.Ordinal);

        var shown = ComponentHtml(html, "shown");
        Assert.Contains(CodeInputComponentRenderer.ShowSearchButtonAttribute, shown, StringComparison.Ordinal);
        Assert.DoesNotContain(CodeInputComponentRenderer.ShowSearchButtonAlwaysAttribute, shown, StringComparison.Ordinal);
        Assert.Contains(CodeInputComponentRenderer.SearchToggleAttribute, shown, StringComparison.Ordinal);

        var fieldIndex = shown.IndexOf("ui-code-input__field", StringComparison.Ordinal);
        var headerRowIndex = shown.IndexOf("ui-input__header-row", StringComparison.Ordinal);
        var scrollerIndex = shown.IndexOf("ui-code-input__scroller", StringComparison.Ordinal);
        var toggleIndex = shown.IndexOf("ui-code-input__search-toggle", StringComparison.Ordinal);
        var expandIndex = shown.IndexOf(WebAttributes.FieldExpand, toggleIndex, StringComparison.Ordinal);
        Assert.True(fieldIndex >= 0 && headerRowIndex > fieldIndex && scrollerIndex > headerRowIndex);
        Assert.True(toggleIndex >= 0 && expandIndex > toggleIndex);

        var always = ComponentHtml(html, "always");
        Assert.Contains(CodeInputComponentRenderer.ShowSearchButtonAttribute, always, StringComparison.Ordinal);
        Assert.Contains(CodeInputComponentRenderer.ShowSearchButtonAlwaysAttribute, always, StringComparison.Ordinal);
        Assert.Contains(CodeInputComponentRenderer.ShowSearchButtonAlwaysAttribute, TagContaining(always, CodeInputComponentRenderer.SearchToggleAttribute), StringComparison.Ordinal);

        var expandedOnly = ComponentHtml(html, "expanded-only");
        var buttonTag = TagContaining(expandedOnly, CodeInputComponentRenderer.SearchToggleAttribute);
        Assert.Contains(" hidden", buttonTag, StringComparison.Ordinal);
        Assert.DoesNotContain(CodeInputComponentRenderer.ShowSearchButtonAlwaysAttribute, buttonTag, StringComparison.Ordinal);

        var expandedAlways = ComponentHtml(html, "expanded-always");
        Assert.Contains($"&quot;{CodeInputComponentRenderer.ShowSearchButtonAlwaysAttribute}&quot;:true", expandedAlways, StringComparison.Ordinal);
    }

    private static string TagContainingElement(string html, string name)
    {
        var marker = $"data-ui-name=\"{name}\"";
        var hit = html.IndexOf(marker, StringComparison.Ordinal);

        Assert.True(hit >= 0, $"Missing element {name}.");

        var start = html.LastIndexOf("<div", hit, StringComparison.Ordinal);
        var end = hit + html.AsSpan(hit).IndexOf('>');

        return html[start..(end + 1)];
    }

    private static string ComponentHtml(string html, string name)
    {
        var marker = $"data-ui-name=\"{name}\"";
        var start = html.IndexOf(marker, StringComparison.Ordinal);

        Assert.True(start >= 0, $"Missing component {name}.");

        var tagStart = html.LastIndexOf("<div", start, StringComparison.Ordinal);
        var next = html.IndexOf("data-ui-name=\"", start + marker.Length, StringComparison.Ordinal);

        return next < 0 ? html[tagStart..] : html[tagStart..next];
    }

    private static string TagContaining(string html, string fragment)
    {
        var hit = html.IndexOf(fragment, StringComparison.Ordinal);

        Assert.True(hit >= 0, $"Missing {fragment}.");

        var start = html.LastIndexOf("<button", hit, StringComparison.Ordinal);
        var end = html.IndexOf("</button>", hit, StringComparison.Ordinal);

        return html[start..(end + 1)];
    }

    private sealed class SearchToggleUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<SearchToggleView, SearchToggleController>(Route);
    }

    private sealed class SearchToggleWebStartup : WebStartupBase<SearchToggleUIStartup>;

    private sealed class SearchToggleController : UIControllerBase;

    private sealed class SearchToggleView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.searchtoggle";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new CodeInputComponent("plain")
                    .SetLanguage(UICodeLanguages.Json)
                    .SetExpandable()
                )
                .AddChild(new StackPanelComponent("shown-host")
                    .AddChild(new CodeInputComponent("shown")
                        .SetLanguage(UICodeLanguages.Json)
                        .SetSearchButtonVisibility()
                        .SetExpandable()
                    )
                )
                .AddChild(new CodeInputComponent("always")
                    .SetLanguage(UICodeLanguages.Json)
                    .SetSearchButtonVisibility(UICodeSearchButtonVisibility.Always)
                    .SetExpandable()
                )
                .AddChild(new CodeInputComponent("expanded-only")
                    .SetLanguage(UICodeLanguages.Json)
                    .SetExpandable(expand => expand.SetSearchButtonVisibility())
                )
                .AddChild(new CodeInputComponent("expanded-always")
                    .SetLanguage(UICodeLanguages.Json)
                    .SetExpandable(expand => expand.SetSearchButtonVisibility(UICodeSearchButtonVisibility.Always))
                );
    }
}
