using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using ResetCast.Sources;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class CityPicker : Form
{
    private readonly Http search = new Http("https://geocoding-api.open-meteo.com");
    private readonly TextBox query = new TextBox { MaxLength = 64, BorderStyle = BorderStyle.None,
        AccessibleName = Pick("도시 이름", "City name") };
    private readonly CityButton find = new CityButton { Text = Pick("검색", "Search") };
    private readonly CityList results = new CityList { AccessibleName = Pick("검색 결과", "Search results") };
    private readonly Label status = new Label { TextAlign = ContentAlignment.MiddleCenter };
    private readonly CityButton ok = new CityButton { Text = Pick("선택", "Select"), Enabled = false, DialogResult = DialogResult.OK };
    private readonly CityButton cancel = new CityButton { Text = Pick("취소", "Cancel"), DialogResult = DialogResult.Cancel };
    private readonly Label heading = new Label { Text = Pick("어느 도시의 날씨를 볼까요?", "Which city should we show?"),
        TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label note = new Label { Text = Pick("검색어와 선택한 도시의 중심 좌표를 Open-Meteo에 보냅니다.",
        "Open-Meteo receives your search and the coordinates of the selected city center.") };
    private readonly Label credit = new Label { Text = "Open-Meteo · GeoNames", TextAlign = ContentAlignment.MiddleLeft };
    internal City Choice => results.SelectedItem as City;

    internal CityPicker()
    {
        Text = Pick("ResetCast · 날씨 지역", "ResetCast · Weather location");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = Tone(0xfff6ea);
        ForeColor = Tone(Renderer.Ink);
        status.ForeColor = credit.ForeColor = note.ForeColor = Tone(0x60594f);
        results.ForeColor = query.ForeColor = ForeColor;
        status.BackColor = results.BackColor = query.BackColor = Paper;
        Controls.AddRange(new Control[] { query, find, results, ok, cancel, heading, note, credit, status });
        Empty();
        CancelButton = cancel;
        find.Click += Search;
        query.TextChanged += delegate { Empty(); };
        query.GotFocus += delegate { AcceptButton = find; Invalidate(); };
        query.LostFocus += delegate { Invalidate(); };
        results.GotFocus += delegate { AcceptButton = ok; };
        results.SelectedIndexChanged += delegate { ok.Enabled = Choice != null; };
        results.DoubleClick += delegate { if (ok.Enabled) ok.PerformClick(); };
    }

    private void Empty(string message = null)
    {
        results.Items.Clear();
        results.Visible = ok.Enabled = false;
        status.Text = message ?? Pick("도시 이름을 두 글자 이상 입력하세요.", "Enter at least two characters to search.");
        status.Visible = true;
        AcceptButton = find;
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
            Empty(Pick("두 글자 이상 입력하세요.", "Enter at least two characters."));
            query.Focus();
            return;
        }
        Empty(Pick("검색 중…", "Searching…"));
        query.ReadOnly = true;
        find.Enabled = false;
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
        ShowResults(cities, search.StatusCode == 200);
    }

    internal void ShowResults(System.Collections.Generic.List<City> cities, bool success)
    {
        query.ReadOnly = false;
        find.Enabled = true;
        if (cities.Count == 0)
        {
            Empty(success ? Pick("일치하는 도시가 없습니다.", "No cities found.") :
                Pick("검색에 실패했습니다. 잠시 후 다시 시도하세요.", "Search failed. Try again later."));
            query.Focus();
            return;
        }
        status.Visible = false;
        results.Visible = true;
        results.Items.AddRange(cities.ToArray());
        results.SelectedIndex = 0;
        AcceptButton = ok;
        results.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { search.Dispose(); body?.Dispose(); title?.Dispose(); }
        base.Dispose(disposing);
    }
}
