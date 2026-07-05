using System.Text.Json;
using System.Text.Json.Serialization;
using Overtick.Core;
using Microsoft.Win32;

namespace Overtick.Tests;

public class RegistryHelperTests
{
    [Fact]
    public void CaptureValue_WhenKeyMissing_HadValueIsFalse()
    {
        var uniqueKey = $@"Software\OvertickTest\{Guid.NewGuid():N}";
        var snapshot = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, uniqueKey, "TestValue");
        Assert.False(snapshot.HadValue);
        Assert.Null(snapshot.Value);
    }

    [Fact]
    public void WriteAndReadDword_RoundTrips()
    {
        var uniqueKey = $@"Software\OvertickTest\{Guid.NewGuid():N}";
        try
        {
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, uniqueKey, "TestDword", 42);
            var value = RegistryHelper.ReadDword(RegistryHive.CurrentUser, uniqueKey, "TestDword");
            Assert.Equal(42, value);
        }
        finally
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
                baseKey.DeleteSubKeyTree(uniqueKey, throwOnMissingSubKey: false);
            }
            catch { /* cleanup best effort */ }
        }
    }

    [Fact]
    public void RestoreSnapshot_RestoresOriginalValue()
    {
        var uniqueKey = $@"Software\OvertickTest\{Guid.NewGuid():N}";
        try
        {
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, uniqueKey, "RestoreTest", 10);
            var snapshot = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, uniqueKey, "RestoreTest");

            RegistryHelper.WriteDword(RegistryHive.CurrentUser, uniqueKey, "RestoreTest", 99);
            Assert.Equal(99, RegistryHelper.ReadDword(RegistryHive.CurrentUser, uniqueKey, "RestoreTest"));

            RegistryHelper.RestoreSnapshot(snapshot);
            Assert.Equal(10, RegistryHelper.ReadDword(RegistryHive.CurrentUser, uniqueKey, "RestoreTest"));
        }
        finally
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
                baseKey.DeleteSubKeyTree(uniqueKey, throwOnMissingSubKey: false);
            }
            catch { /* cleanup */ }
        }
    }

    [Fact]
    public void RestoreSnapshot_WhenValueDidNotExist_DeletesValue()
    {
        var uniqueKey = $@"Software\OvertickTest\{Guid.NewGuid():N}";
        try
        {
            var snapshot = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, uniqueKey, "Missing");
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, uniqueKey, "Missing", 1);
            RegistryHelper.RestoreSnapshot(snapshot);
            Assert.Null(RegistryHelper.ReadDword(RegistryHive.CurrentUser, uniqueKey, "Missing"));
        }
        finally
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
                baseKey.DeleteSubKeyTree(uniqueKey, throwOnMissingSubKey: false);
            }
            catch { /* cleanup */ }
        }
    }
}

public class BackupManagerTests
{
    [Fact]
    public void CreateSessionBackup_WritesValidJson()
    {
        var manager = new BackupManager();
        var path = manager.CreateSessionBackup();
        try
        {
            Assert.True(File.Exists(path));
            var session = manager.LoadSession(path);
            Assert.NotEmpty(session.SessionId);
            Assert.Empty(session.Entries);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void AddEntry_PersistsTweakId()
    {
        var manager = new BackupManager();
        var path = manager.CreateSessionBackup();
        try
        {
            manager.AddEntry(path, new BackupEntry
            {
                TweakId = "game-mode-on",
                Data = new Dictionary<string, object?> { ["test"] = true }
            });
            var session = manager.LoadSession(path);
            Assert.Single(session.Entries);
            Assert.Equal("game-mode-on", session.Entries[0].TweakId);
            Assert.Contains("game-mode-on", session.AppliedTweakIds);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}

public class TweakCatalogTests
{
    [Fact]
    public void SafeProfile_ContainsCoreTweaks()
    {
        var ids = TweakCatalog.GetProfileTweakIds("safe");
        Assert.Contains("game-mode-on", ids);
        Assert.Contains("hags-on", ids);
        Assert.DoesNotContain("hvci-off", ids);
    }

    [Fact]
    public void CompetitiveProfile_IncludesNetworkTweaks()
    {
        var ids = TweakCatalog.GetProfileTweakIds("competitive");
        Assert.Contains("nagle-off", ids);
        Assert.Contains("mmcss-game-priority", ids);
    }

    [Fact]
    public void MaxProfile_IncludesModerateTweaks()
    {
        var ids = TweakCatalog.GetProfileTweakIds("max");
        Assert.Contains("hvci-off", ids);
        Assert.Contains("mpo-disable", ids);
    }
}

public class DefinitionLoaderTests
{
    [Fact]
    public void Load_FindsDefinitionsFromOutputDirectory()
    {
        var loader = new DefinitionLoader();
        var file = loader.Load();
        Assert.NotEmpty(file.Tweaks);
        Assert.Contains(file.Tweaks, t => t.Id == "game-mode-on");
    }
}
