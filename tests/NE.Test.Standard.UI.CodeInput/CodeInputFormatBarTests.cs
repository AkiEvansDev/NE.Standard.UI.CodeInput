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
/// The Markdown format bar is on unless the field turns it off: the root carries the switch the client reads, and a field written
/// <c>SetFormatBar(false)</c> carries none.
/// </summary>
public sealed class CodeInputFormatBarTests
{
    private const string Route = "/format";

    [Fact]
    public async Task TheRootCarriesTheSwitchUnlessTheFieldTurnsItOff()
    {
        var html = await RenderAsync();

        Assert.Contains(CodeInputComponentRenderer.FormatBarAttribute, RenderedView.TagWith(html, "data-ui-name=\"notes\""), StringComparison.Ordinal);
        Assert.DoesNotContain(CodeInputComponentRenderer.FormatBarAttribute, RenderedView.TagWith(html, "data-ui-name=\"plain\""), StringComparison.Ordinal);
    }

    private static Task<string> RenderAsync()
        => RenderedView.RenderRouteAsync<FormatWebStartup, FormatUIStartup>(Route, services: static services => _ = services.AddCodeInput());

    private sealed class FormatUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<FormatView, FormatController>(Route);
    }

    private sealed class FormatWebStartup : WebStartupBase<FormatUIStartup>;

    private sealed class FormatController : UIControllerBase;

    private sealed class FormatView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.format";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new CodeInputComponent("notes")
                    .SetLanguage(UICodeLanguages.Markdown)
                )
                .AddChild(new CodeInputComponent("plain")
                    .SetLanguage(UICodeLanguages.Markdown)
                    .SetFormatBar(false)
                );
    }
}
