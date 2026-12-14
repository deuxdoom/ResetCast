using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ResetCast.Sources;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void CityDialog(City city)
    {
        using var dialog = new CityPicker();
        var controls = dialog.Controls;
        var input = controls.OfType<TextBox>().Single();
        var list = controls.OfType<ListBox>().Single();
        var select = controls.OfType<Button>().Single(b => b.DialogResult == DialogResult.OK);
        var labels = controls.OfType<Label>().ToArray();
        _ = dialog.Handle;
        _ = list.Handle;
        var config = new IniFile
        {
            ["WeatherCity"] = new string(Voice.Ko ? '한' : 'W', 128),
            ["WeatherLat"] = city.Latitude, ["WeatherLon"] = city.Longitude
        };
        var longName = City.Load(config);
        input.Text = "Seoul";
        dialog.ShowResults(new() { city, longName }, true);
        Require(select.Enabled && dialog.Choice == city, "first city is selected");
        list.SelectedIndex = 1;
        var area = new Rectangle(0, 0, 3840, 2160);
        foreach (int dpi in new[] { 96, 120, 144, 168, 192, 240, 288, 144, 144 })
        {
            dialog.Arrange(dpi, area);
            foreach (var label in labels)
            {
                Require(label.Height >= label.GetPreferredSize(new Size(label.Width, 0)).Height,
                    "city label height " + dpi);
                Require(!label.Bounds.IntersectsWith(input.Bounds), "city label over input");
            }
            foreach (Control c in controls)
                Require(dialog.ClientRectangle.Contains(c.Bounds), "weather element outside form");
            foreach (var b in controls.OfType<Button>())
                Require(b.Width >= TextRenderer.MeasureText(b.Text, b.Font).Width && b.Height >= b.Font.Height,
                    "city button text");
            Require(input.Height >= input.PreferredHeight && dialog.Choice == longName, "city selection on resize");
            Require(list.GetItemHeight(1) > list.GetItemHeight(0) &&
                    list.GetItemHeight(1) <= list.ClientSize.Height,
                    $"long city {dpi} dpi, row heights {list.GetItemHeight(0)}, {list.GetItemHeight(1)} in {list.ClientSize.Height}");
        }
        dialog.Arrange(192, new Rectangle(3840, 1520, 960, 640));
        Require(dialog.Width <= 960 && dialog.Height <= 640, "small monitor");
        input.Text = "서울";
        Require(!select.Enabled && dialog.Choice == null && list.Items.Count == 0, "clear stale city");
        dialog.ShowResults(new(), false);
        Require(!input.ReadOnly && !select.Enabled, "allow retry after search error");
    }
}
