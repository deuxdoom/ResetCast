using System;
using System.IO;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void SettingsChecks()
    {
        string dir = Path.Combine(Path.GetTempPath(), "ResetCast-" + Guid.NewGuid().ToString("N"));
        string ini = Path.Combine(dir, "ResetCast.ini");
        Directory.CreateDirectory(dir);
        try
        {
            var settings = new Settings(dir, dir);
            Require(File.Exists(ini), "settings beside executable");
            var config = settings.Config;
            Require(config["ClockMode"] == "rotate" && Sources.City.Load(config) == null, "weather opt-in");
            Require(config.Enabled("ForecastAlerts") && config["ForecastThreshold"] == "70" &&
                    !config.Enabled("WhamFallback") && !config.Enabled("Ntfy") &&
                    !config.Enabled("CodexKeepAlive") && !config.Enabled("PetMode") &&
                    config["ChannelSeconds"] == "15" && config.Enabled("IdlePlay"), "local defaults");
            File.WriteAllText(ini, "# local\nSound=false\nSize=75\nExample=한글\n");
            config = new Settings(dir, dir).Config;
            Require(!config.Enabled("Sound") && config["Size"] == "75", "read local file");
            config["PetMode"] = "true";
            config.Save();
            var again = new Settings(dir, dir);
            Require(again.Config["PetMode"] == "true" && again.Config["Example"] == "한글" &&
                    File.ReadAllText(ini).StartsWith("# local"), "preserve local edits");
            File.WriteAllText(ini, "");
            Require(new Settings(dir, dir).Config["Size"] == "100", "empty settings");
        }
        finally
        {
            File.Delete(ini);
            Directory.Delete(dir);
        }
    }
}
