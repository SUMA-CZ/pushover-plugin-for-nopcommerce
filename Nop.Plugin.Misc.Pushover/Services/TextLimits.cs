namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// Cuts texts to Pushover's limits instead of letting Pushover reject them (SND-6)
/// </summary>
public static class TextLimits
{
    public const string Ellipsis = "…";

    /// <summary>
    /// Returns the text cut to at most maxLength characters, ending with an ellipsis when cut.
    /// A surrogate pair is never split
    /// </summary>
    public static string Cut(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;
        if (maxLength <= Ellipsis.Length)
            return text[..maxLength];

        var length = maxLength - Ellipsis.Length;
        if (char.IsHighSurrogate(text[length - 1]))
            length--;
        return text[..length] + Ellipsis;
    }

    /// <summary>
    /// A URL is cut without an ellipsis
    /// </summary>
    public static string CutUrl(string url) =>
        string.IsNullOrEmpty(url) || url.Length <= PushoverDefaults.UrlMaxLength ? url ?? string.Empty : url[..PushoverDefaults.UrlMaxLength];
}
