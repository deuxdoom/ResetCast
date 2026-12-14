using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using ResetCast.Sources;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed class CityPicker : Form
{
    private readonly Http search = new Http("https://geocoding-api.open-meteo.com");
    private readonly TextBox query = new TextBox { MaxLength = 64 };
    private readonly Button find = new Button { Text = Pick("검색", "Search") };
    private readonly ListBox results = new ListBox { IntegralHeight = false, HorizontalScrollbar = true };
    private readonly Label status = new Label { AutoEllipsis = true };
    private readonly Button ok = new Button { Text = Pick("선택", "Select"), Enabled = false, DialogResult = DialogResult.OK };
    internal City Choice => results.SelectedItem as City;

    internal CityPicker()
    {
        Text = Pick("ResetCast · 날씨 지역", "ResetCast · Weather location");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(390, 285);
        var cancel = new Button { Text = Pick("취소", "Cancel"), DialogResult = DialogResult.Cancel };
        var note = new Label { Text = Pick("도시명을 입력하세요. 검색어와 선택한 도시의 중심 좌표를\nOpen-Meteo에 보냅니다.",
            "Enter a city. Open-Meteo receives the search text and the\ncoordinates of the selected city center.") };
        note.SetBounds(14, 12, 362, 34);
        query.SetBounds(14, 49, 272, 24);
        find.SetBounds(294, 46, 82, 26);
        results.SetBounds(14, 81, 362, 123);
        status.SetBounds(14, 213, 362, 21);
        status.Text = "Open-Meteo · GeoNames";
        ok.SetBounds(204, 244, 82, 27);
        cancel.SetBounds(294, 244, 82, 27);
        Controls.AddRange(new Control[] { note, query, find, results, status, ok, cancel });
        AcceptButton = find;
        CancelButton = cancel;
        find.Click += Search;
        query.TextChanged += delegate { results.Items.Clear(); ok.Enabled = false; AcceptButton = find; };
        results.SelectedIndexChanged += delegate { ok.Enabled = Choice != null; };
        results.DoubleClick += delegate { if (ok.Enabled) ok.PerformClick(); };
    }

    internal static string SearchName(string name) => name switch
    {
        "서울" => "서울특별시",
        "인천" or "대전" or "대구" or "부산" or "광주" or "울산" => name + "광역시",
        "제주" => "제주시",
        "세종" => "세종특별자치시",
        _ => name
    };

    private async void Search(object sender, EventArgs e)
    {
        string name = query.Text.Trim();
        if (name.Length < 2)
        {
            status.Text = Pick("두 글자 이상 입력하세요.", "Enter at least two characters.");
            return;
        }
        results.Items.Clear();
        query.Enabled = find.Enabled = ok.Enabled = false;
        status.Text = Pick("검색 중…", "Searching…");
        string path = "/v1/search?count=8&language=" + Pick("ko", "en") + "&name=";
        var cities = await Task.Run(() =>
        {
            string key = SearchName(name);
            var list = City.Results(search.Get(path + Uri.EscapeDataString(key)));
            // 두 글자 검색은 완전 일치만 지원하므로 '수원'은 '수원시'로 한 번 더 찾습니다.
            if (list.Count == 0 && search.StatusCode == 200 && key.Length == 2 &&
                key[0] is >= '가' and <= '힣' && key[1] is >= '가' and <= '힣')
                list = City.Results(search.Get(path + Uri.EscapeDataString(key + "시")));
            return list;
        });
        if (IsDisposed || Disposing) return;
        query.Enabled = find.Enabled = true;
        foreach (var city in cities) results.Items.Add(city);
        status.Text = cities.Count > 0 ? "Open-Meteo · GeoNames" :
            search.StatusCode == 200 ? Pick("일치하는 도시가 없습니다.", "No cities found.") :
            Pick("검색에 실패했습니다. 잠시 후 다시 시도하세요.", "Search failed. Try again later.");
        if (cities.Count == 0) { query.Focus(); return; }
        results.SelectedIndex = 0;
        AcceptButton = ok;
        results.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) search.Dispose();
        base.Dispose(disposing);
    }
}
