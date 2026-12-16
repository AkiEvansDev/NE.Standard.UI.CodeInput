using System;
using System.Threading.Tasks;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Controllers;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// Scroll-edge fade on <see cref="CodeInputComponent"/> is opt-in (<c>SetScrollFade</c>), omitted by default, and independently
/// overridable for the modal dialog via <c>SetExpandable</c>.
/// </summary>
public sealed class CodeInputScrollFadeTests
{
    private const string Route = "/scroll-fade";

    [Fact]
    public async Task ScrollFadeIsOptInAndSupportsExpandedDialogOverride()
    {
        var html = await RenderedView.RenderRouteAsync<ScrollFadeWebStartup, ScrollFadeUIStartup>(Route, services: static services => _ = services.AddCodeInput());

        var unset = RenderedView.TagWith(html, "data-ui-name=\"unset\"");
        Assert.DoesNotContain(CodeInputComponentRenderer.ScrollFadeAttribute, unset, StringComparison.Ordinal);

        var enabled = RenderedView.TagWith(html, "data-ui-name=\"enabled\"");
        Assert.Contains(CodeInputComponentRenderer.ScrollFadeAttribute, enabled, StringComparison.Ordinal);

        var disabled = RenderedView.TagWith(html, "data-ui-name=\"disabled\"");
        Assert.DoesNotContain(CodeInputComponentRenderer.ScrollFadeAttribute, disabled, StringComparison.Ordinal);

        var expandedOn = ComponentHtml(html, "expanded-on");
        Assert.DoesNotContain($"{CodeInputComponentRenderer.ScrollFadeAttribute}=", RenderedView.TagWith(html, "data-ui-name=\"expanded-on\""), StringComparison.Ordinal);
        Assert.Contains($"&quot;{CodeInputComponentRenderer.ScrollFadeAttribute}&quot;:true", expandedOn, StringComparison.Ordinal);

        var expandedOff = ComponentHtml(html, "expanded-off");
        Assert.Contains(CodeInputComponentRenderer.ScrollFadeAttribute, RenderedView.TagWith(html, "data-ui-name=\"expanded-off\""), StringComparison.Ordinal);
        Assert.Contains($"&quot;{CodeInputComponentRenderer.ScrollFadeAttribute}&quot;:false", expandedOff, StringComparison.Ordinal);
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

    private sealed class ScrollFadeUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<ScrollFadeView, ScrollFadeController>(Route);
    }

    private sealed class ScrollFadeWebStartup : WebStartupBase<ScrollFadeUIStartup>;

    private sealed class ScrollFadeController : UIControllerBase;

    private sealed class ScrollFadeView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.scrollfade";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new CodeInputComponent("unset"))
                .AddChild(new CodeInputComponent("enabled")
                    .SetScrollFade()
                )
                .AddChild(new CodeInputComponent("disabled")
                    .SetScrollFade(false)
                )
                .AddChild(new CodeInputComponent("expanded-on")
                    .SetExpandable(static expand => expand.SetScrollFade())
                )
                .AddChild(new CodeInputComponent("expanded-off")
                    .SetScrollFade()
                    .SetExpandable(static expand => expand.SetScrollFade(false))
                );
    }
}
