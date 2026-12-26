using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NE.Standard.UI.Abstractions.Effects;
using NE.Standard.UI.Abstractions.Styling;
using NE.Standard.UI.Application;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.Authoring.Views;
using NE.Standard.UI.Client;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Actions;
using NE.Standard.UI.Components.BuiltIns.Layouts;
using NE.Standard.UI.Controllers;
using NE.Standard.UI.Primitives.Annotations;
using NE.Standard.UI.Primitives.Constants;
using NE.Standard.UI.Primitives.Styling;
using NE.Standard.UI.Shell.Commands;
using NE.Standard.UI.Startup;
using NE.Standard.UI.Testing;
using NE.Standard.UI.Web.Abstractions.Rendering;
using NE.Standard.UI.Web.Abstractions.Theming;
using NE.Standard.UI.Web.CodeInput;
using NE.Standard.UI.Web.Startup;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// Inline header title renaming and multiple right-aligned header action buttons on <see cref="CodeInputComponent"/>.
/// </summary>
public sealed partial class CodeInputTitleRenameTests
{
    private const string Route = "/code-title-rename";

    [Fact]
    public void EnablingInlineRenameWithoutWritableRenamedTitleBindingIsRefused()
    {
        ServiceCollection services = new();
        WebStartupBuilder.Configure<MissingRenamedTitleWebStartup, MissingRenamedTitleUIStartup>(services);
        using ServiceProvider provider = services.BuildServiceProvider();

        InvalidOperationException missing = Assert.Throws<InvalidOperationException>(provider.GetRequiredService<UIApplication>);

        Assert.Contains(nameof(IRenamableComponent.RenamedTitle), missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EditableTitleRendersPencilTriggerValueHolderAndMultipleHeaderActions()
    {
        var html = await RenderedView.RenderRouteAsync<TitleRenameWebStartup, TitleRenameUIStartup>(Route, services: static services => _ = services.AddCodeInput());
        var editable = ComponentHtmlUntil(html, "editable", "top-host");

        Assert.Contains(WebAttributes.TextRenamable, editable, StringComparison.Ordinal);
        Assert.Contains($"{WebAttributes.ValueKind}=\"{WebValueKinds.TextTitle}\"", editable, StringComparison.Ordinal);
        Assert.Contains("ui-input__rename", editable, StringComparison.Ordinal);
        Assert.Contains(WebAttributes.TextRenameTrigger, editable, StringComparison.Ordinal);
        Assert.Contains(WebAttributes.ValueHolder, editable, StringComparison.Ordinal);

        var headerIndex = editable.IndexOf(WebClassNames.InputHeader, StringComparison.Ordinal);
        var actionsIndex = editable.IndexOf(WebClassNames.InputHeaderAction, StringComparison.Ordinal);
        var pencilIndex = editable.IndexOf("ui-input__rename", StringComparison.Ordinal);
        var firstButtonIndex = editable.IndexOf("data-ui-name=\"reset-btn\"", StringComparison.Ordinal);
        var secondButtonIndex = editable.IndexOf("data-ui-name=\"delete-btn\"", StringComparison.Ordinal);
        var dividerIndex = editable.IndexOf(WebClassNames.InputHeaderDivider, StringComparison.Ordinal);
        var searchIndex = editable.IndexOf("ui-code-input__search-toggle", StringComparison.Ordinal);
        var expandIndex = editable.IndexOf("ui-input__expand", StringComparison.Ordinal);

        Assert.True(headerIndex >= 0 && actionsIndex > headerIndex && pencilIndex > actionsIndex);
        Assert.True(firstButtonIndex > pencilIndex && secondButtonIndex > firstButtonIndex && dividerIndex > secondButtonIndex);
        Assert.True(searchIndex > dividerIndex && expandIndex > searchIndex);
        Assert.Contains("ui-color--danger", editable[secondButtonIndex..dividerIndex], StringComparison.Ordinal);

        var topHost = TagContainingElement(html, "top-host");
        Assert.Contains("data-ui-clip-reach=\"glyph\"", topHost, StringComparison.Ordinal);

        var topEditable = ComponentHtmlUntil(html, "top-editable", "search-trailing");
        Assert.DoesNotContain(WebClassNames.InputHeaderDivider, topEditable, StringComparison.Ordinal);

        var searchTrailing = ComponentHtmlUntil(html, "search-trailing", "locked");
        Assert.Contains(CodeInputComponentRenderer.SearchOnlyTrailingAttribute, searchTrailing, StringComparison.Ordinal);
        Assert.Contains(WebClassNames.InputHeaderDivider, searchTrailing, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RenameAsyncCommitsOnEditableAndReadOnlyCodeInputAndHonoursGatesAndServerRefusal()
    {
        await using UITestApp app = UITestApp.Create<TitleRenameUIStartup>();
        UITestPage page = await app.OpenAsync(Route, cancellationToken: TestContext.Current.CancellationToken);
        TitleRenameController controller = page.Controller<TitleRenameController>();
        UIClientComponent editable = page.Component("editable");
        UIClientComponent locked = page.Component("locked");

        // Works while IsReadOnly = true blocks editing the code body.
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => editable.SetValueAsync("// blocked", TestContext.Current.CancellationToken));
        UIClientCommandResult renamed = await editable.RenameAsync("  StorageHealthCheck.cs  ", TestContext.Current.CancellationToken);

        Assert.True(renamed.Succeeded);
        Assert.Equal("StorageHealthCheck.cs", editable.Title);
        Assert.Equal("StorageHealthCheck.cs", controller.FileName);
        Assert.Equal(1, controller.RenameCount);

        // Command normalization/refusal rolls the title back to the previous caption.
        UIClientCommandResult refused = await editable.RenameAsync("reserved.cs", TestContext.Current.CancellationToken);

        Assert.True(refused.Succeeded);
        Assert.Equal("StorageHealthCheck.cs", editable.Title);
        Assert.Equal("StorageHealthCheck.cs", controller.FileName);

        // Renamable = false blocks direct reader rename until RenameItemEffect opens a one-shot rename.
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => locked.RenameAsync("Blocked.cs", TestContext.Current.CancellationToken));

        _ = await page.Component("open-locked-rename").ClickAsync(TestContext.Current.CancellationToken);
        UIClientCommandResult unlocked = await locked.RenameAsync("OpenedOnce.cs", TestContext.Current.CancellationToken);

        Assert.True(unlocked.Succeeded);
        Assert.Equal("OpenedOnce.cs", locked.Title);
        Assert.Equal("OpenedOnce.cs", controller.LockedFileName);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => locked.RenameAsync("BlockedAgain.cs", TestContext.Current.CancellationToken));
    }

    private static string ComponentHtmlUntil(string html, string name, string nextName)
    {
        var marker = $"data-ui-name=\"{name}\"";
        var start = html.IndexOf(marker, StringComparison.Ordinal);

        Assert.True(start >= 0, $"Missing component {name}.");

        var tagStart = html.LastIndexOf("<div", start, StringComparison.Ordinal);
        var next = html.IndexOf($"data-ui-name=\"{nextName}\"", start + marker.Length, StringComparison.Ordinal);

        return next < 0 ? html[tagStart..] : html[tagStart..next];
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

    private sealed class MissingRenamedTitleUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<MissingRenamedTitleView, TitleRenameController>(Route);
    }

    private sealed class MissingRenamedTitleWebStartup : WebStartupBase<MissingRenamedTitleUIStartup>;

    private sealed class MissingRenamedTitleView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.rename.missing";

        protected override IVisualComponent CreateContent()
            => new CodeInputComponent("broken")
                .SetTitle("Program.cs")
                .SetRenamable(true);
    }

    private sealed class TitleRenameUIStartup : UIStartupBase
    {
        protected override void ConfigureApplication(UIApplicationBuilder application)
            => application.Route<TitleRenameView, TitleRenameController>(Route);
    }

    private sealed class TitleRenameWebStartup : WebStartupBase<TitleRenameUIStartup>;

    private sealed partial class TitleRenameController : UIControllerBase
    {
        private string _acceptedName = "DiskHealthCheck.cs";

        [RecursiveMember]
        public partial string FileName { get; set; } = "DiskHealthCheck.cs";

        [RecursiveMember]
        public partial string LockedFileName { get; set; } = "Locked.cs";

        [RecursiveMember]
        public partial string Code { get; set; } = "class A {}";

        [RecursiveMember]
        public partial bool IsReadOnly { get; set; } = true;

        public int RenameCount { get; private set; }

        [UICommand]
        public void ValidateFileName()
        {
            RenameCount++;

            if (string.Equals(FileName, "reserved.cs", StringComparison.OrdinalIgnoreCase))
            {
                FileName = _acceptedName;
                return;
            }

            _acceptedName = FileName;
        }

        [UICommand]
        public UICommandResult OpenLockedRename()
            => UICommandResult.Ok([new RenameItemEffect("locked")]);
    }

    private sealed class TitleRenameView : UIViewBase, IUIViewDefinition
    {
        public static string ViewKey => "test.codeinput.rename";

        protected override IVisualComponent CreateContent()
            => new StackPanelComponent()
                .AddChild(new CodeInputComponent("editable")
                    .Editable<TitleRenameController>(static c => c.FileName, renameCommand: nameof(TitleRenameController.ValidateFileName))
                    .BindValue<TitleRenameController>(static c => c.Code)
                    .BindIsReadOnly<TitleRenameController>(static c => c.IsReadOnly)
                    .SetHeaderActions(
                        new ButtonComponent("reset-btn")
                            .SetVariant(UIButtonVariant.Ghost)
                            .SetIcon(UIGlyphs.Restart)
                            .SetTooltip("Reset"),
                        new ButtonComponent("delete-btn")
                            .SetVariant(UIButtonVariant.Ghost)
                            .SetIcon(UIGlyphs.Delete)
                            .SetIconColor(UIThemeColor.Danger)
                            .SetTooltip("Delete")
                    )
                    .SetSearchButtonVisibility(UICodeSearchButtonVisibility.Always)
                    .SetExpandable()
                )
                .AddChild(new StackPanelComponent("top-host")
                    .AddChild(new CodeInputComponent("top-editable")
                        .SetTitlePlacement(UIInputTitlePlacement.Top)
                        .Editable<TitleRenameController>(static c => c.FileName)
                    )
                )
                .AddChild(new CodeInputComponent("search-trailing")
                    .Editable<TitleRenameController>(static c => c.FileName)
                    .SetSearchButtonVisibility()
                )
                .AddChild(new CodeInputComponent("locked")
                    .BindTitle<TitleRenameController>(static c => c.LockedFileName)
                    .BindRenamedTitle<TitleRenameController>(static c => c.LockedFileName)
                    .SetRenamable(false)
                )
                .AddChild(new ButtonComponent("open-locked-rename")
                    .SetTitle("Rename locked")
                    .OnClick(nameof(TitleRenameController.OpenLockedRename))
                );
    }
}
