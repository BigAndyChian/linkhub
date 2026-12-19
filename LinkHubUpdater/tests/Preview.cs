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
        Text = "LinkHub Updater 1.12.2";
        _versionBadge.Text = "v1.12.2";
        using var icon = new Icon("Assets/LinkHub.ico", 48, 48);
        _brandIcon.Image?.Dispose();
        _brandIcon.Image = icon.ToBitmap();
        Size = MinimumSize;
        _apk = new UpdateFile("fixture", 22001, false, "");
        _downloadKind = StatusKind.Success;
        _detected = [new Device("192.0.2.1:36433", "A3", 22101, "A"),
                     new Device("192.0.2.2:5555", "E3-DBB1", 20091, "B", true)];
        _connectionKind = StatusKind.Success;
        _initialConnection = () => LF("✓  已发现 {0} 台 LinkHub", "✓  LinkHub devices found ({0})", 2);
        SetLabel(_status, L("下载完成，升级文件已保存到 Cache。自动发现设备后可点击继续，也可手动连接。", "APK saved to Cache. Continue after a device is discovered, or connect manually."), 9.5f, UiWeight.Regular, TextRole.Muted);
        Meter(100, L("下载 100%", "Downloaded 100%"));
        RefreshPage();
        PerformLayout();
        CapturePage("welcome");
        _next.PerformClick();
        if (_page != 1 || _grid.Rows.Count != 2 || _next.Enabled) throw new Exception("Continue");
        if (!_clean.Visible || _clean.Checked || _clean.Width > _clean.Parent!.Width) throw new Exception("Clean install option");
        if (!_fixedPort.Visible || !_fixedPort.Checked) throw new Exception("Port 5555 option");
        CapturePage("selection");
        _selectAll.PerformClick();
        if (!_next.Enabled || Selected().Length != 1) throw new Exception("Eligibility");
        if (!_termux.Visible || !_termuxNote.Visible || _grid.Rows[1].Cells[_termux.Index].Value is not false ||
            !_grid.Rows[0].Cells[_termux.Index].ReadOnly) throw new Exception("Termux default");
        CapturePage("devices");
        _grid.Rows[1].Cells[_termux.Index].Value = true;
        var extra = _detected[1] with { Endpoint = "192.0.2.3:5555", Serial = "C" };
        ShowDevices([extra, _detected[1]]);
        _selectAll.PerformClick();
        if (_grid.Rows[1].Cells[_termux.Index].Value is not true || _grid.Rows[0].Cells[_termux.Index].Value is not false)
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
        SetLabel(_upgradeTitle, LF("正在升级 {0} 台设备…", "Updating {0} device(s)…", 2), 12.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_upgradeHint, L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network."), 9.5f, UiWeight.Regular, TextRole.Muted);
        UpdateUpgradeProgress(52);
        RefreshPage();
        Meter(52, LF("升级 {0}%", "Updating {0}%", 52));
        PerformLayout();
        CapturePage("progress");
        _page = 3;
        _verifiedCount.Text = "1";
        _warningCount.Text = "0";
        _failedCount.Text = "0";
        _cancelledCount.Text = "0";
        _cancelledTile.Visible = false;
        RefreshPage();
        PerformLayout();
        CapturePage("results");
        Console.WriteLine($"Layout {UiText.LanguageCode} {ClientSize} grid={_grid.Height}");
    }

    private void CapturePage(string page)
    {
        PerformLayout();
        if (_page > 0 && _grid.Visible && _grid.Height < _grid.ColumnHeadersHeight + _grid.RowTemplate.Height * Math.Min(3, Math.Max(1, _grid.Rows.Count)))
            throw new Exception($"{page} grid height {_grid.Height}");
        foreach (Button button in AllControls(this).OfType<Button>())
        {
            if (button.Visible && button.Parent is not null &&
                (!button.Parent.ClientRectangle.Contains(button.Bounds) || button.Width < 10 || button.Height < 10))
                throw new Exception($"{page} clipped {button.Text} {button.Bounds} in {button.Parent.ClientSize}");
        }
        foreach (Control control in AllControls(this))
        {
            if (!control.Visible || control.Parent is null) continue;
            if (control is Label or FluentCheckBox)
            {
                if (control.Right > control.Parent.ClientRectangle.Right + 2 || control.Bottom > control.Parent.ClientRectangle.Bottom + 2)
                    throw new Exception($"{page} overflow {(control is Label l ? l.Text : ((CheckBox)control).Text)} {control.Bounds} in {control.Parent.ClientSize}");
            }
        }
        if (UiText.LanguageCode is not ("en" or "zh-cn" or "fr")) return;
        using var image = new Bitmap(Width, Height);
        DrawToBitmap(image, new Rectangle(Point.Empty, Size));
        Directory.CreateDirectory("obj/preview");
        image.Save($"obj/preview/{UiText.LanguageCode}-{page}.png");
    }

    private static IEnumerable<Control> AllControls(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control descendant in AllControls(child)) yield return descendant;
        }
    }
}
