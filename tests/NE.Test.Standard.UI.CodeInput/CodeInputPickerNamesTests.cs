using System.Collections.Generic;
using NE.Standard.UI.Authoring.Components;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Components.BuiltIns.Inputs;
using NE.Standard.UI.Components.BuiltIns.Models;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>
/// The code field's status bar pickers list names, not words: every option is content but the package's own two words, and the
/// line-ending placeholder the engine writes is content too, and each picker is named by its tooltip; here because this project is the one that stands over every package.
/// </summary>
public sealed class CodeInputPickerNamesTests
{
    [Theory]
    [InlineData(UICodeInputRegions.Language, UICodeInputStrings.PlainText)]
    [InlineData(UICodeInputRegions.Encoding, UICodeInputStrings.Utf8Bom)]
    [InlineData(UICodeInputRegions.LineEnding, null)]
    public void APickersOptionsAreContentButThePackagesWords(string region, string? word)
    {
        SelectComponent picker = Assert.IsType<SelectComponent>(new CodeInputComponent().Regions[region]);
        IReadOnlyList<OptionItem> options = Assert.IsType<IReadOnlyList<OptionItem>>(picker.Items, exactMatch: false);

        Assert.NotEmpty(options);

        foreach (OptionItem option in options)
            Assert.Equal(option.Title != word, option.IsContent);
    }

    [Fact]
    public void TheLineEndingPlaceholderIsContent()
    {
        SelectComponent picker = Assert.IsType<SelectComponent>(new CodeInputComponent().Regions[UICodeInputRegions.LineEnding]);

        Assert.True(picker.IsContent(IPlaceholderInputComponent.PlaceholderProperty));
        Assert.False(Assert.IsType<SelectComponent>(new CodeInputComponent().Regions[UICodeInputRegions.Language]).IsContent(IPlaceholderInputComponent.PlaceholderProperty));
    }

    /// <summary>A combobox takes no name from its tooltip, so each picker is named by the tooltip's word as well.</summary>
    [Theory]
    [InlineData(UICodeInputRegions.TabSize, UICodeInputStrings.Indentation)]
    [InlineData(UICodeInputRegions.Encoding, UICodeInputStrings.Encoding)]
    [InlineData(UICodeInputRegions.LineEnding, UICodeInputStrings.LineEnding)]
    [InlineData(UICodeInputRegions.Language, UICodeInputStrings.Language)]
    public void APickerIsNamedByItsTooltip(string region, string word)
    {
        SelectComponent picker = Assert.IsType<SelectComponent>(new CodeInputComponent().Regions[region]);

        Assert.Equal(word, picker.AccessibleName?.Key);
        Assert.Equal(word, picker.Tooltip?.Key);
    }
}
