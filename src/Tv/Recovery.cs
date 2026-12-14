using System;
using System.Net.NetworkInformation;
using ResetCast.Sources;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private readonly string[] errors = new string[3];

    private void NetworkChanged(object sender, NetworkAvailabilityEventArgs e)
    {
        if (e.IsAvailable) Dispatch(() => Recover(false));
    }

    private void Recover(bool clockChanged)
    {
        site.Resume(true, clockChanged);
        source.Refresh();
    }

    internal static string Error(int status) => status switch
    {
        0 => "NET",
        429 => "429",
        >= 500 and < 600 => "5XX",
        _ => "ERR"
    };

    private void Receive(ResetFeed feed, GlobalState data, int code)
    {
        bool stale = data != null && data.Stale(feed, site.Now);
        errors[(int)feed] = data == null ? Error(code) : stale ? "!" : null;
        if (data != null && !stale && feed != ResetFeed.Status) globalAt = site.Now;
    }

    private Frame Mark(Frame f, DateTimeOffset now)
    {
        string error = errors[0] ?? errors[1] ?? errors[2];
        bool failed = status == PersonalStatus.Failed;
        if (failed) error ??= "ERR";
        bool stale = f.Mode == Screen.Forecast ? errors[1] != null || brain.GlobalData.ForecastUntil <= now :
            f.Mode == Screen.Watch ? errors[0] != null || errors[1] != null :
            f.Mode == Screen.OnAir && failed;
        if (stale && f.Big != null && f.Big != "--") f.Big += "*";
        f.Badge = error ?? f.Badge ?? (stale ? "!" : null);
        return f;
    }
}
