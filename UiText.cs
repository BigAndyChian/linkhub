global using static LinkHubUpdater.UiText;
using System.Globalization;

namespace LinkHubUpdater;

internal static class UiText
{
    public static string L(string chinese, string english) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
}
