namespace LinkHubAppManager;

internal sealed class LocalizedControls
{
    private readonly List<Action> _bindings = [];
    public LocalizedControls(Control root) => Capture(root);
    private void Capture(Control control)
    {
        string? source = L10n.Source(control.Text);
        // User-authored text and historical logs must never be translated.
        if (control is not TextBoxBase && source is not null) _bindings.Add(() => control.Text = L10n.T(source));
        if (control is TextBox text && L10n.Source(text.PlaceholderText) is string placeholder)
        {
            _bindings.Add(() => text.PlaceholderText = L10n.T(placeholder));
        }
        if (control is ComboBox combo && combo.Items.Count > 0 && combo.Items.Cast<object>().All(x => x is string s && L10n.Source(s) is not null))
        {
            string[] items = combo.Items.Cast<string>().Select(s => L10n.Source(s)!).ToArray();
            _bindings.Add(() => { int index = combo.SelectedIndex; combo.Items.Clear(); combo.Items.AddRange(items.Select(L10n.T).Cast<object>().ToArray()); combo.SelectedIndex = index; });
        }
        if (control is DataGridView grid)
            foreach (DataGridViewColumn column in grid.Columns)
            {
                string? header = L10n.Source(column.HeaderText);
                if (header is not null) _bindings.Add(() => column.HeaderText = L10n.T(header));
            }
        foreach (Control child in control.Controls) Capture(child);
    }
    public void Apply() { foreach (var action in _bindings) action(); }
    public static void Once(Control root) => new LocalizedControls(root).Apply();
}

internal static class AppBranding
{
    public static System.Drawing.Icon CreateIcon()
    {
        using var stream = typeof(AppBranding).Assembly.GetManifestResourceStream("LinkHubAppManager.Assets.LinkHub.ico")!;
        using var icon = new System.Drawing.Icon(stream);
        return (System.Drawing.Icon)icon.Clone();
    }
}
