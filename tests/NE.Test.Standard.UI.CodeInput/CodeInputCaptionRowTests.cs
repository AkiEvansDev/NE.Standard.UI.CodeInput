using NE.Standard.UI.Abstractions.Styling;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Inputs;
using NE.Standard.UI.Primitives.Styling;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// A code field places its header band inside its box by default (<see cref="UIInputTitlePlacement.Inside"/>), leaving no external caption
/// row above the box unless <see cref="UIInputTitlePlacement.Top"/> is asked for explicitly.
/// </summary>
public sealed class CodeInputCaptionRowTests
{
    [Fact]
    public void ACodeFieldDefaultsToAnInsideHeaderWithNoExternalCaptionRow()
    {
        CodeInputComponent byDefault = new CodeInputComponent().SetTitle("Script").SetExpandable();
        CodeInputComponent inside = new CodeInputComponent().SetTitle("Script").SetTitlePlacement(UIInputTitlePlacement.Inside);
        CodeInputComponent top = new CodeInputComponent().SetTitle("Script").SetTitlePlacement(UIInputTitlePlacement.Top);

        Assert.Null(UIFieldBoxes.CaptionRowBox(byDefault, UIResponsiveTier.Base));
        Assert.Null(UIFieldBoxes.CaptionRowBox(inside, UIResponsiveTier.Base));
        Assert.Equal(UISize.Medium, UIFieldBoxes.CaptionRowBox(top, UIResponsiveTier.Base));
    }

    [Fact]
    public void ASingleLineFieldAskedForAnInsideCaptionHasNone()
    {
        TextInputComponent text = new TextInputComponent().SetTitle("Name").SetTitlePlacement(UIInputTitlePlacement.Inside);

        Assert.Null(UIFieldBoxes.CaptionRowBox(text, UIResponsiveTier.Base));
    }
}
