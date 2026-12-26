using System.Threading.Tasks;
using DemoApp.CodeInput;
using NE.Standard.UI.Client;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Testing;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A code field's settings take from the page only what its status bar offers: a tab stop of one to eight, a listed encoding and
/// language, LF or CRLF or none; a forged write leaves the controller as it was.
/// </summary>
public sealed class CodeInputWriteCheckTests
{
    [Fact]
    public async Task ATabStopTheBarDoesNotOfferIsRefused()
    {
        await using UITestApp app = UITestApp.Create<CodeInputAppStartup>();
        (UITestPage page, UIClientComponent editor) = await OpenAsync(app);

        _ = await editor.SetAsync(CodeInputComponent.TabSizeProperty, "0", TestContext.Current.CancellationToken);
        _ = await editor.SetAsync(CodeInputComponent.TabSizeProperty, "9", TestContext.Current.CancellationToken);
        _ = await editor.SetAsync(CodeInputComponent.TabSizeProperty, 1000, TestContext.Current.CancellationToken);

        Assert.Equal(4, page.Controller<CodeInputController>().TabSize);

        _ = await editor.SetAsync(CodeInputComponent.TabSizeProperty, "2", TestContext.Current.CancellationToken);

        Assert.Equal(2, page.Controller<CodeInputController>().TabSize);
    }

    [Fact]
    public async Task AnEncodingTheBarDoesNotListIsRefused()
    {
        await using UITestApp app = UITestApp.Create<CodeInputAppStartup>();
        (UITestPage page, UIClientComponent editor) = await OpenAsync(app);

        _ = await editor.SetAsync(CodeInputComponent.EncodingProperty, "ebcdic", TestContext.Current.CancellationToken);
        _ = await editor.SetAsync(CodeInputComponent.EncodingProperty, null, TestContext.Current.CancellationToken);

        Assert.Equal(UICodeEncodings.Utf8, page.Controller<CodeInputController>().Encoding);

        _ = await editor.SetAsync(CodeInputComponent.EncodingProperty, UICodeEncodings.Windows1251, TestContext.Current.CancellationToken);

        Assert.Equal(UICodeEncodings.Windows1251, page.Controller<CodeInputController>().Encoding);
    }

    [Fact]
    public async Task ALineEndingIsLfCrLfOrNone()
    {
        await using UITestApp app = UITestApp.Create<CodeInputAppStartup>();
        (UITestPage page, UIClientComponent editor) = await OpenAsync(app);

        _ = await editor.SetAsync(CodeInputComponent.LineEndingProperty, "cr", TestContext.Current.CancellationToken);

        Assert.Null(page.Controller<CodeInputController>().LineEnding);

        _ = await editor.SetAsync(CodeInputComponent.LineEndingProperty, UICodeLineEndings.CrLf, TestContext.Current.CancellationToken);

        Assert.Equal(UICodeLineEndings.CrLf, page.Controller<CodeInputController>().LineEnding);

        _ = await editor.SetAsync(CodeInputComponent.LineEndingProperty, null, TestContext.Current.CancellationToken);

        Assert.Null(page.Controller<CodeInputController>().LineEnding);
    }

    [Fact]
    public async Task ALanguageTheBarDoesNotListIsRefused()
    {
        await using UITestApp app = UITestApp.Create<CodeInputAppStartup>();
        (UITestPage page, UIClientComponent editor) = await OpenAsync(app);

        _ = await editor.SetAsync(CodeInputComponent.LanguageProperty, "cobol", TestContext.Current.CancellationToken);

        Assert.Equal(UICodeLanguages.CSharp, page.Controller<CodeInputController>().Language);

        _ = await editor.SetAsync(CodeInputComponent.LanguageProperty, UICodeLanguages.Python, TestContext.Current.CancellationToken);

        Assert.Equal(UICodeLanguages.Python, page.Controller<CodeInputController>().Language);
    }

    private static async Task<(UITestPage Page, UIClientComponent Editor)> OpenAsync(UITestApp app)
    {
        UITestPage page = await app.OpenAsync(CodeInputDemoView.EditorRoute, cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(false);

        return (page, page.ComponentBoundTo(nameof(CodeInputController.Code)));
    }
}
