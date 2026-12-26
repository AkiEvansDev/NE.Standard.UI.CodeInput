using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NE.Standard.UI.Abstractions.Styling;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A Markdown display's own styles reach the client as the declarations it writes on each run: a colour as the theme's ink, a font
/// list quoted, a weight and a slant; a display given none carries nothing, and a style the framework would refuse fails at once. Its
/// picture sources reach the client as the author gave them, and one the browser could read as another address fails at once too.
/// Its line-break switch is on the root only where the author turned it on.
/// </summary>
public sealed class MarkdownDisplayStylesTests
{
    private const string Route = "/markdown-styles";

    [Fact]
    public async Task TheRootCarriesEachRunsDeclarations()
    {
        var html = await RenderAsync();
        var tag = RenderedView.TagWith(html, "data-ui-name=\"styled\"");
        var json = WebUtility.HtmlDecode(AttributeValue(tag, MarkdownDisplayComponentRenderer.StylesAttribute));

        using JsonDocument styles = JsonDocument.Parse(json);
        JsonElement marks = styles.RootElement.GetProperty("marks");
        JsonElement span = styles.RootElement.GetProperty("spans")[0];

        Assert.Equal("color: var(--ui-color-accent-ink); font-weight: 700;", marks.GetProperty("strong").GetString());
        Assert.Equal("font-style: normal;", marks.GetProperty("emphasis").GetString());
        Assert.Equal("\"", span.GetProperty("open").GetString());
        Assert.Equal("\"", span.GetProperty("close").GetString());
        Assert.Equal("font-family: \"Lora\", serif; font-style: italic;", span.GetProperty("css").GetString());
        Assert.Equal("color: var(--ui-text-muted);", marks.GetProperty("code").GetString());

        Assert.DoesNotContain(MarkdownDisplayComponentRenderer.StylesAttribute, RenderedView.TagWith(html, "data-ui-name=\"plain\""), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnlyADisplayRenderedWithADocumentIsMarkedAwaitingItsDraw()
    {
        var html = await RenderAsync();

        Assert.Contains($" {WebAttributes.AwaitsDraw}", RenderedView.TagWith(html, "data-ui-name=\"written\""), StringComparison.Ordinal);
        Assert.DoesNotContain(WebAttributes.AwaitsDraw, RenderedView.TagWith(html, "data-ui-name=\"plain\""), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnlyADisplayDrawingLineBreaksCarriesTheSwitch()
    {
        var html = await RenderAsync();

        Assert.Contains($" {MarkdownDisplayComponentRenderer.LineBreaksAttribute}", RenderedView.TagWith(html, "data-ui-name=\"lines\""), StringComparison.Ordinal);
        Assert.DoesNotContain(MarkdownDisplayComponentRenderer.LineBreaksAttribute, RenderedView.TagWith(html, "data-ui-name=\"plain\""), StringComparison.Ordinal);
        Assert.DoesNotContain(MarkdownDisplayComponentRenderer.LineBreaksAttribute, RenderedView.TagWith(html, "data-ui-name=\"written\""), StringComparison.Ordinal);
    }

    [Fact]
    public void AStyleTheFrameworkWouldRefuseFailsWhereItIsWritten()
    {
        MarkdownDisplayComponent display = new();

        _ = Assert.Throws<InvalidOperationException>(() => display.SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { FontFamily = "x; color: red" }));
        _ = Assert.Throws<InvalidOperationException>(() => display.SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { FontFamily = "," }));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => display.SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { FontWeight = 1001 }));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => display.SetMarkStyle((UIMarkdownMark)99, new UIMarkdownTextStyle()));
        _ = Assert.Throws<ArgumentException>(() => display.AddSpanStyle(" ", "\"", new UIMarkdownTextStyle()));

        _ = display.AddSpanStyle("\"", "\"", new UIMarkdownTextStyle());

        _ = Assert.Throws<InvalidOperationException>(() => display.AddSpanStyle("\"", "'", new UIMarkdownTextStyle()));
    }

    [Fact]
    public async Task TheRootCarriesThePictureSourcesTheAuthorGave()
    {
        var html = await RenderAsync();
        var json = WebUtility.HtmlDecode(AttributeValue(RenderedView.TagWith(html, "data-ui-name=\"styled\""), MarkdownDisplayComponentRenderer.ImageSourcesAttribute));

        Assert.Equal(["https://cdn.example.com", "/media/"], JsonSerializer.Deserialize<string[]>(json)!);
        Assert.DoesNotContain(MarkdownDisplayComponentRenderer.ImageSourcesAttribute, RenderedView.TagWith(html, "data-ui-name=\"plain\""), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://cdn.example.com")]
    [InlineData("http://cdn.example.com:8080/pictures/")]
    [InlineData("HTTPS://CDN.example.com")]
    [InlineData("/media/")]
    [InlineData("/")]
    public void APictureSourceIsASiteOrAPathOfThisOne(string source)
        => Assert.Equal([source], new MarkdownDisplayComponent().AddImageSource(source).ImageSources);

    [Theory]
    [InlineData("//cdn.example.com")]
    [InlineData("/\\cdn.example.com")]
    [InlineData("/media\\..\\api")]
    [InlineData("/media?x=1")]
    [InlineData("/media/#top")]
    [InlineData(" /media/")]
    [InlineData("/me dia/")]
    [InlineData("media/")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAA")]
    [InlineData("ftp://cdn.example.com")]
    [InlineData("https://user@cdn.example.com")]
    [InlineData("https://cdn.example.com/?x=1")]
    [InlineData("https:cdn.example.com")]
    [InlineData("https:/cdn.example.com")]
    [InlineData("https:cdn.example.com/a://b")]
    [InlineData("https:\\\\cdn.example.com")]
    [InlineData("https://cdn.example.com\\pictures")]
    [InlineData("")]
    public void APictureSourceTheBrowserCouldReadAsAnotherFailsWhereItIsWritten(string source)
    {
        MarkdownDisplayComponent display = new();

        _ = Assert.ThrowsAny<ArgumentException>(() => display.AddImageSource(source));
        Assert.Empty(display.ImageSources);
    }

    [Fact]
    public void AMarkStyledAgainTakesTheNewStyle()
    {
        UIMarkdownTextStyle bold = new() { FontWeight = 700 };
        MarkdownDisplayComponent display = new MarkdownDisplayComponent()
            .SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { Italic = true })
            .SetMarkStyle(UIMarkdownMark.Strong, bold);

        Assert.Same(bold, Assert.Single(display.MarkStyles!).Style);
    }

    [Fact]
    public async Task CodeInputRootCarriesMarkSpanAndInlineCompletionDeclarations()
    {
        var html = await RenderAsync();
        var tag = RenderedView.TagWith(html, "data-ui-name=\"styled-editor\"");
        var stylesJson = WebUtility.HtmlDecode(AttributeValue(tag, CodeInputComponentRenderer.StylesAttribute));
        var completionsJson = WebUtility.HtmlDecode(AttributeValue(tag, CodeInputComponentRenderer.CompletionItemsAttribute));

        using JsonDocument styles = JsonDocument.Parse(stylesJson);
        JsonElement marks = styles.RootElement.GetProperty("marks");
        JsonElement spans = styles.RootElement.GetProperty("spans");

        Assert.Equal("color: var(--ui-text-muted); font-style: italic;", marks.GetProperty("emphasis").GetString());
        Assert.Equal("\"", spans[0].GetProperty("open").GetString());
        Assert.Equal("\"", spans[0].GetProperty("close").GetString());
        Assert.Equal("color: var(--ui-color-primary-ink);", spans[0].GetProperty("css").GetString());
        Assert.Equal("<START>", spans[1].GetProperty("open").GetString());
        Assert.Equal(string.Empty, spans[1].GetProperty("close").GetString());
        Assert.Equal("color: var(--ui-color-warning-ink); font-weight: 600;", spans[1].GetProperty("css").GetString());

        using JsonDocument completions = JsonDocument.Parse(completionsJson);
        JsonElement items = completions.RootElement.GetProperty("items");
        JsonElement triggers = completions.RootElement.GetProperty("triggers");

        Assert.Equal("{{user}}", items[0].GetProperty("label").GetString());
        Assert.Equal("User's display name", items[0].GetProperty("detail").GetString());
        Assert.Equal("variable", items[0].GetProperty("kind").GetString());
        Assert.Equal("{{", Assert.Single(triggers.EnumerateArray()).GetString());
    }

    [Fact]
    public void CodeInputValidatesStylesAndCompletionsWhereTheyAreWritten()
    {
        CodeInputComponent editor = new();

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => editor.SetMarkStyle((UIMarkdownMark)99, new UIMarkdownTextStyle()));
        _ = Assert.Throws<ArgumentException>(() => editor.AddSpanStyle(" ", "\"", new UIMarkdownTextStyle()));
        _ = Assert.Throws<ArgumentException>(() => editor.AddSpanStyle("\"", " ", new UIMarkdownTextStyle()));
        _ = Assert.Throws<ArgumentException>(() => editor.AddCompletion(" "));
        _ = Assert.Throws<ArgumentException>(() => editor.SetCompletionTriggers(" "));

        _ = editor.AddTokenStyle("<START>", new UIMarkdownTextStyle { FontWeight = 600 });

        _ = Assert.Throws<InvalidOperationException>(() => editor.AddSpanStyle("<START>", "</START>", new UIMarkdownTextStyle()));

        _ = editor
            .AddCompletion("{{user}}", detail: "User")
            .SetCompletionItems([new UICodeCompletion("{{char}}", detail: "Character")])
            .SetCompletionTriggers("{{", "{{");

        Assert.Equal("{{char}}", Assert.Single(editor.CompletionItems).Label);
        Assert.Equal(["{{"], editor.CompletionTriggers);
    }

    private static string AttributeValue(string tag, string attribute)
    {
        var at = tag.IndexOf($"{attribute}=\"", StringComparison.Ordinal);

        Assert.True(at >= 0, $"No {attribute} on {tag}.");

        var start = at + attribute.Length + 2;

        return tag[start..tag.IndexOf('"', start, StringComparison.Ordinal)];
    }

    private static Task<string> RenderAsync()
        => RenderedView.RenderRouteAsync<StylesWebStartup, StylesUIStartup>(Route, services: static services => _ = services.AddCodeInput());

    private sealed class StylesUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<StylesView>(Route);
    }

    private sealed class StylesWebStartup : WebStartupBase<StylesUIStartup>;

    private sealed class StylesView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.markdown-styles";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new MarkdownDisplayComponent("styled")
                    .SetMarkStyle(UIMarkdownMark.Strong, new UIMarkdownTextStyle { Color = UIThemeColor.Accent, FontWeight = 700 })
                    .SetMarkStyle(UIMarkdownMark.Emphasis, new UIMarkdownTextStyle { Italic = false })
                    .SetMarkStyle(UIMarkdownMark.Code, new UIMarkdownTextStyle { Color = UIThemeColor.Muted })
                    .AddSpanStyle("\"", "\"", new UIMarkdownTextStyle { FontFamily = "Lora, serif", Italic = true })
                    .AddImageSource("https://cdn.example.com")
                    .AddImageSource("/media/")
                )
                .AddChild(new MarkdownDisplayComponent("plain"))
                .AddChild(new MarkdownDisplayComponent("written").SetText("# Notes"))
                .AddChild(new MarkdownDisplayComponent("lines").SetText("one\ntwo").SetLineBreaks(true))
                .AddChild(new CodeInputComponent("styled-editor")
                    .SetLanguage(UICodeLanguages.Markdown)
                    .SetMarkStyle(UIMarkdownMark.Emphasis, new UIMarkdownTextStyle { Color = UIThemeColor.Muted, Italic = true })
                    .AddSpanStyle("\"", "\"", new UIMarkdownTextStyle { Color = UIThemeColor.Primary })
                    .AddTokenStyle("<START>", new UIMarkdownTextStyle { Color = UIThemeColor.Warning, FontWeight = 600 })
                    .AddCompletion("{{user}}", detail: "User's display name", kind: "variable")
                    .SetCompletionTriggers("{{")
                );
    }
}
