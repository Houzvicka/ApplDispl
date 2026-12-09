using System.Globalization;

namespace ApplDispl.Core.Hid;

/// <summary>Parsing helpers for HID device interface paths such as
/// <c>\\?\hid#vid_05ac&amp;pid_9236#9&amp;24558be9&amp;0&amp;0000#{...}</c>.</summary>
public static class HidPath
{
    public const ushort AppleVendorId = 0x05AC;

    public static bool TryParseIds(string path, out ushort vendorId, out ushort productId)
    {
        vendorId = 0;
        productId = 0;
        return TryGetHex(path, "vid_", out vendorId) && TryGetHex(path, "pid_", out productId);
    }

    public static bool IsApple(string path) =>
        TryParseIds(path, out var vid, out _) && vid == AppleVendorId;

    /// <summary>Composite-device interface number from "mi_NN", or null for non-composite paths.</summary>
    public static int? GetInterfaceNumber(string path)
    {
        int i = path.IndexOf("mi_", StringComparison.OrdinalIgnoreCase);
        if (i < 0 || i + 5 > path.Length) return null;
        return int.TryParse(path.AsSpan(i + 3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    private static bool TryGetHex(string path, string key, out ushort value)
    {
        value = 0;
        int i = path.IndexOf(key, StringComparison.OrdinalIgnoreCase);
        if (i < 0 || i + key.Length + 4 > path.Length) return false;
        return ushort.TryParse(path.AsSpan(i + key.Length, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
    }
}
