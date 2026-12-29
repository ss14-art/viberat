using Robust.Shared.IoC;
using Robust.Shared.Localization;

namespace Content.Shared.Localizations;

/// <summary>Resolves fields that may contain either a localization ID or display text.</summary>
public static class LocalizedText
{
    public static string Get(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text ?? string.Empty;

        return IoCManager.Resolve<ILocalizationManager>().TryGetString(text, out var value)
            ? value
            : text;
    }
}
