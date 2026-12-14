namespace LinkHubUpdater;

internal static partial class UiText
{
    internal static void PreviewLanguage(string code)
    {
        _initialized = true;
        _languageCode = _overrideCode = code;
    }
}

internal sealed partial class UpdaterForm
{
    internal static void CheckLayout()
    {
        foreach (var lang in new[] { "en", "zh-cn", "fr", "de", "es", "it", "cz", "hu", "ja", "kr", "zh-tw" })
        {
            UiText.PreviewLanguage(lang);
            using var window = new UpdaterForm();
            window.Shown -= window.StartDiscovery;
            window.ShowInTaskbar = false;
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(-20000, -20000);
            window.Show();
            window.Preview(lang);
            window.Close();
            using var dialog = new ConnectionDialog();
            using var guide = new SetupGuide();
            foreach (Form popup in new Form[] { dialog, guide })
            {
                popup.ShowInTaskbar = false;
                popup.StartPosition = FormStartPosition.Manual;
                popup.Location = new Point(-20000, -20000);
                popup.Show();
                if (lang == "en")
                {
                    using var image = new Bitmap(popup.Width, popup.Height);
                    popup.DrawToBitmap(image, new Rectangle(Point.Empty, popup.Size));
                    image.Save($"obj/preview/{popup.GetType().Name}.png");
                }
                if (popup == guide) ((Button)guide.AcceptButton!).PerformClick();
                popup.Close();
            }
        }
        UiText.PreviewLanguage("en");
    }

    private void Preview(string lang)
    {
        Text = "LinkHub Updater 1.10.0";
        _versionBadge.Text = "v1.10.0";
        using var icon = new Icon("Assets/LinkHub.ico", 48, 48);
        _brandIcon.Image?.Dispose();
        _brandIcon.Image = icon.ToBitmap();
        Size = MinimumSize;
        _apk = new UpdateFile("fixture", 22001, false, "");
        _detected = [new Device("192.0.2.1:36433", "A3", 22101, "A"),
                     new Device("192.0.2.2:5555", "E3-DBB1", 20091, "B", true)];
        _initialConnection = () => LF("✓  已发现 {0} 台 LinkHub", "✓  LinkHub devices found ({0})", 2);
        Meter(100, L("升级文件已就绪", "Update ready"));
        RefreshPage();
        CapturePage("welcome");
        _next.PerformClick();
        if (_page != 1 || _grid.Rows.Count != 2 || _next.Enabled) throw new Exception("Continue");
        if (!_clean.Visible || _clean.Checked || _clean.Width > _clean.Parent!.Width) throw new Exception("Clean install option");
        CapturePage("selection");
        _selectAll.PerformClick();
        if (!_next.Enabled || Selected().Length != 1) throw new Exception("Eligibility");
        if (!_termux.Visible || !_termuxNote.Visible || _grid.Rows[1].Cells[_termux.Index].Value is not true ||
            !_grid.Rows[0].Cells[_termux.Index].ReadOnly) throw new Exception("Termux default");
        CapturePage("devices");
        _grid.Rows[1].Cells[_termux.Index].Value = false;
        var extra = _detected[1] with { Endpoint = "192.0.2.3:5555", Serial = "C" };
        ShowDevices([extra, _detected[1]]);
        _selectAll.PerformClick();
        if (_grid.Rows[1].Cells[_termux.Index].Value is not false || _grid.Rows[0].Cells[_termux.Index].Value is not true)
            throw new Exception("Termux choices lost after rescan");
        ShowDevices([extra with { HasTermux = false }]);
        RefreshPage();
        if (_termux.Visible || _termuxNote.Visible) throw new Exception("Termux absent");
        ShowDevices(_detected);
        RefreshPage();
        var minimum = MinimumSize;
        MinimumSize = Size.Empty;
        ClientSize = new Size(780, 510);
        PerformLayout();
        if (!VerticalScroll.Visible || !HorizontalScroll.Visible || Controls[0].Height < AutoScrollMinSize.Height)
            throw new Exception($"No scroll {DisplayRectangle} {Controls[0].Size}");
        MinimumSize = minimum;
        Size = minimum;
        _page = 2;
        RefreshPage();
        Meter(52, LF("升级 {0}%", "Updating {0}%", 52));
        CapturePage("progress");
        _page = 3;
        RefreshPage();
        CapturePage("results");
        Console.WriteLine($"Layout {lang} {ClientSize} grid={_grid.Height}");
    }

    private void CapturePage(string page)
    {
        PerformLayout();
        if (_deviceCard.Visible && _grid.Height < _grid.ColumnHeadersHeight + _grid.RowTemplate.Height * 2)
            throw new Exception($"{page} grid height {_grid.Height}");
        foreach (Button b in _next.Parent!.Controls)
            if (b.Visible && !b.Parent!.ClientRectangle.Contains(b.Bounds))
                throw new Exception($"{page} clipped {b.Text} {b.Bounds} in {b.Parent.ClientSize}");
        if (UiText.LanguageCode is not ("en" or "zh-cn" or "fr")) return;
        using var image = new Bitmap(Width, Height);
        DrawToBitmap(image, new Rectangle(Point.Empty, Size));
        Directory.CreateDirectory("obj/preview");
        image.Save($"obj/preview/{UiText.LanguageCode}-{page}.png");
    }
}
