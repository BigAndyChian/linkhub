namespace LinkHubAppManager;

internal static class ScreenshotService
{
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static bool IsPng(byte[] data) => data.Length >= PngSignature.Length && data.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature);

    public static string CreateFileName(string deviceModel)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string safeModel = new(deviceModel.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        safeModel = safeModel.Trim().Trim('.', '_');
        if (safeModel.Length == 0) safeModel = "Android";
        return $"LinkHub_{safeModel}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
    }

    public static void SavePng(byte[] png, string targetPath)
    {
        if (!IsPng(png)) throw new InvalidDataException(L10n.T("ADB 未返回有效的 PNG 截图。"));
        string temporaryPath = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporaryPath, png);
            File.Move(temporaryPath, targetPath);
        }
        finally
        {
            try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); } catch { }
        }
    }
}
