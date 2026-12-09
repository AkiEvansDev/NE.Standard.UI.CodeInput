namespace NE.Standard.UI.CodeInput;

/// <summary>
/// Controls when a <see cref="CodeInputComponent"/> shows its caption-row find/replace toggle button.
/// </summary>
public enum UICodeSearchButtonVisibility
{
    /// <summary>Hides the caption-row toggle button; find and replace remain available through keyboard shortcuts (<c>Ctrl+F</c>, <c>Ctrl+H</c>).</summary>
    Hidden = 0,

    /// <summary>Shows the caption-row toggle button on touch and hoverless devices (<c>(hover: none)</c>, <c>(pointer: coarse)</c>).</summary>
    Touch = 1,

    /// <summary>Shows the caption-row toggle button on every device, including desktop pointers.</summary>
    Always = 2
}
