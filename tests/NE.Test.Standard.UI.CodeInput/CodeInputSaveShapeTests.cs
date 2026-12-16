using System.Collections.Generic;
using NE.Standard.UI.CodeInput;
using NE.Standard.UI.Primitives.Interaction;
using Xunit;

namespace NE.Test.Standard.UI.CodeInput;

/// <summary>A code field's Ctrl+S takes literal arguments as its other forms take bound ones.</summary>
public sealed class CodeInputSaveShapeTests
{
    [Fact]
    public void ASaveTakesLiteralArguments()
    {
        CodeInputComponent field = new CodeInputComponent("draft").OnSaveLiteral("Save", new KeyValuePair<string, object?>("document", "readme"));

        Assert.Equal(CodeInputEvents.Save, Assert.Single(field.Events).Name);
        Assert.Equal(UIActionArgumentKind.Literal, field.Events[0].Action.Arguments["document"].Kind);
        Assert.Equal("readme", field.Events[0].Action.Arguments["document"].Value);
    }
}
