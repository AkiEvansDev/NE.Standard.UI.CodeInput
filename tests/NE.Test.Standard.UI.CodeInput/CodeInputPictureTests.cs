using System;
using System.Threading.Tasks;
using DemoApp.CodeInput;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Controllers;
using NE.Standard.UI.Primitives.Annotations;
using NE.Standard.UI.Shell.Commands;
using NE.Standard.UI.Shell.Files;
using NE.Standard.UI.Shell.Sessions;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A picture pasted or dropped into a code field's Markdown: only a field with a command to answer takes one, with its size limit
/// and accepted types on the root; the answer names an address and never the picture itself; and the demo keeps what it serves.
/// </summary>
public sealed class CodeInputPictureTests
{
    private const string Route = "/pictures";

    [Fact]
    public async Task OnlyAFieldWithACommandTakesPicturesWithItsLimits()
    {
        var html = await RenderAsync();
        var taking = RenderedView.TagWith(html, "data-ui-name=\"taking\"");
        var plain = RenderedView.TagWith(html, "data-ui-name=\"plain\"");

        Assert.Contains(CodeInputComponentRenderer.ImagesAttribute, taking, StringComparison.Ordinal);
        Assert.Contains($"{WebAttributes.FileMaxSize}=\"1024\"", taking, StringComparison.Ordinal);
        Assert.Contains($"{CodeInputComponentRenderer.ImageAcceptAttribute}=\"image/png, .jpg\"", taking, StringComparison.Ordinal);

        // No command, no pictures: a paste is text, whatever limits the field was given.
        Assert.DoesNotContain(CodeInputComponentRenderer.ImagesAttribute, plain, StringComparison.Ordinal);
        Assert.DoesNotContain(WebAttributes.FileMaxSize, plain, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("  DATA:image/gif,x")]
    public void TheAnswerNeverPutsThePictureItselfIntoTheText(string address)
        => Assert.Throws<ArgumentException>(() => new InsertImageEffect("selection", address));

    [Fact]
    public void TheAnswerCarriesTheSelectionAndTheAddressAsWritten()
    {
        InsertImageEffect effect = new("s1", " /_ne/content/markdown/abc ");

        Assert.Equal(InsertImageEffect.EffectKind, effect.Kind);
        Assert.Equal("s1", effect.Selection);
        Assert.Equal("/_ne/content/markdown/abc", effect.Address);
        _ = Assert.Throws<ArgumentException>(() => new InsertImageEffect(" ", "/a.png"));
    }

    [Fact]
    public async Task TheDemoKeepsAPictureByItsBytesAndServesItBack()
    {
        MarkdownPictures pictures = new(new Addresses());
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        var address = pictures.Keep(png);

        Assert.NotNull(address);
        Assert.StartsWith("/content/" + MarkdownPictures.KeyPrefix, address, StringComparison.Ordinal);
        Assert.Equal(address, pictures.Keep(png));

        using UIContent? served = await pictures.ResolveAsync(new UIContentRequest { Session = new UserSessionState { SessionId = "s", Language = "en", CreatedAtUtc = DateTime.UtcNow, LastSeenAtUtc = DateTime.UtcNow }, Key = address["/content/".Length..] }, TestContext.Current.CancellationToken);

        Assert.NotNull(served);
        Assert.Equal("image/png", served.ContentType);

        // The bytes decide: a page or a script under a picture's name is no picture.
        Assert.Null(pictures.Keep("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8.ToArray()));
    }

    private sealed class Addresses : IUIContentAddressResolver
    {
        public string AddressOf(string key)
            => "/content/" + key;
    }

    private static Task<string> RenderAsync()
        => RenderedView.RenderRouteAsync<PicturesWebStartup, PicturesUIStartup>(Route, services: static services => _ = services.AddCodeInput());

    private sealed class PicturesUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<PicturesView, PicturesController>(Route);
    }

    private sealed class PicturesWebStartup : WebStartupBase<PicturesUIStartup>;

    private sealed class PicturesController : UIControllerBase
    {
        public string Address { get; } = "/a.png";

        [UICommand]
        public UICommandResult AddPicture(string selection)
            => UICommandResult.Ok([new InsertImageEffect(selection, Address)]);
    }

    private sealed class PicturesView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.pictures";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new CodeInputComponent("taking")
                    .SetLanguage(UICodeLanguages.Markdown)
                    .SetMaxFileSize(1024)
                    .SetAccept("image/png, .jpg")
                    .OnImageUpload(nameof(PicturesController.AddPicture))
                )
                .AddChild(new CodeInputComponent("plain")
                    .SetLanguage(UICodeLanguages.Markdown)
                    .SetMaxFileSize(1024)
                );
    }
}
