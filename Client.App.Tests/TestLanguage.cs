using System.Globalization;
using System.Runtime.CompilerServices;

namespace Client.App.Tests;

// Row P0.278 (TASK-1204): the tests read the English texts on each computer, whatever the language of its system. A test of a
// language does its work inside In.
internal static class TestLanguage
{
    [ModuleInitializer]
    internal static void UseEnglish() => CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

    internal static void In(string language, Action work)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            work();
        }
        finally
        {
            UseEnglish();
        }
    }
}
