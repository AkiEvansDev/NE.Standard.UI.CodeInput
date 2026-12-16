using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Controllers;
using NE.Standard.UI.Primitives.Annotations;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Hosting;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A negative debounce is no wait — the setter refuses one, a binding may still bring one: the code input's field writes none on the
/// first paint, and a patch drops it the same way.
/// </summary>
public sealed partial class CodeInputDebounceRenderTests
{
    private const string Route = "/debounce";

    [Fact]
    public async Task ANegativeDebounceIsLeftOffTheFirstPaint()
    {
        (var html, _) = await RenderAsync(-5);

        Assert.DoesNotContain(WebAttributes.InputDebounce, RenderedView.TagWith(html, "data-ui-name=\"bound\""), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ADebounceOfNoLessThanNothingIsWritten()
    {
        (var html, _) = await RenderAsync(300);

        Assert.Contains($"{WebAttributes.InputDebounce}=\"300\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task APatchReadsTheBoundDebounceThroughTheNonNegativeCount()
    {
        (_, WebRenderMetadata metadata) = await RenderAsync(300);

        Assert.Contains($"\"{WebDomConverters.NonNegativeCount}\"", WebShellRenderer.SerializeMetadata(metadata), StringComparison.Ordinal);
    }

    private static Task<(string Html, WebRenderMetadata Metadata)> RenderAsync(int debounce)
        => RenderedView.RenderRouteResultAsync<DebounceWebStartup, DebounceUIStartup>(Route, new NamedRenderValues(new Dictionary<string, object?> { [nameof(CodeInputComponent.DebounceMilliseconds)] = debounce }), static services => _ = services.AddCodeInput());

    private sealed class DebounceUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<DebounceView, DebounceController>(Route);
    }

    private sealed class DebounceWebStartup : WebStartupBase<DebounceUIStartup>;

    private sealed partial class DebounceController : UIControllerBase
    {
        [RecursiveMember]
        public partial int? Debounce { get; set; }
    }

    private sealed class DebounceView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.code-input.debounce";

        protected override IVisualComponent CreateContent()
            => new ContainerComponent().AddChild(new CodeInputComponent("bound").BindDebounceMilliseconds(nameof(DebounceController.Debounce)));
    }
}
