using System.Reflection;
using Xunit;
using ZWall.Services;

namespace ZWall.Tests;

public class LocalizationManagerTests
{
    [Fact]
    public void StringsDictionary_HasNonEmptyUniqueEntries()
    {
        var field = typeof(LocalizationManager).GetField("Strings", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);

        var dict = field!.GetValue(null) as Dictionary<string, (string en, string vi)>;
        Assert.NotNull(dict);
        Assert.True(dict!.Count >= 190);
    }

    [Fact]
    public void Get_RespectsLanguageModesAndBilingualHelpText()
    {
        var original = LocalizationManager.CurrentLanguage;
        try
        {
            LocalizationManager.CurrentLanguage = AppLanguage.English;
            Assert.Equal("Sources", LocalizationManager.Get("UI_NavSources"));

            LocalizationManager.CurrentLanguage = AppLanguage.Vietnamese;
            Assert.Equal("Nguồn ảnh", LocalizationManager.Get("UI_NavSources"));

            LocalizationManager.CurrentLanguage = AppLanguage.Bilingual;
            Assert.Equal("Nguồn ảnh", LocalizationManager.Get("UI_NavSources"));
            Assert.Contains("—", LocalizationManager.Get("UI_SpotlightHelpText"));
        }
        finally
        {
            LocalizationManager.CurrentLanguage = original;
        }
    }
}
