using ApplDispl.Core.Hid;

namespace ApplDispl.Core.Brightness;

/// <summary>Chooses which HID feature value on an interface is the brightness control. Pure logic, no device access.</summary>
public static class BrightnessCapSelector
{
    public const ushort MonitorUsagePage = 0x0082;
    public const ushort BrightnessUsage = 0x0010;
    public const ushort AppleVendorUsagePage = 0x8005;
    public const ushort AppleVendorBrightnessUsage = 0x1009;
    private const ushort SensorUsagePage = 0x0020;
    private const ushort PresetUsagePage = 0xFF20;

    /// <summary>Order of preference: (1) the standard Monitor/Brightness usage, (2) the Apple vendor usage,
    /// (3) a last-resort single-value control whose range looks like a brightness range (max &gt;= 400),
    /// never a sensor or colour-preset field. Returns null when nothing qualifies.</summary>
    public static HidValueCap? Select(IReadOnlyList<HidValueCap> caps)
    {
        var canonical = caps.FirstOrDefault(c => c.UsagePage == MonitorUsagePage && c.Usage == BrightnessUsage && HasUsableRange(c));
        if (canonical != null) return canonical;

        var vendor = caps.FirstOrDefault(c => c.UsagePage == AppleVendorUsagePage && c.Usage == AppleVendorBrightnessUsage && HasUsableRange(c));
        if (vendor != null) return vendor;

        return caps.FirstOrDefault(c =>
            c.UsagePage != SensorUsagePage && c.UsagePage != PresetUsagePage &&
            c.ReportCount == 1 && HasUsableRange(c) && NormalizedMax(c) >= 400);
    }

    public static bool HasUsableRange(HidValueCap c) => NormalizedMax(c) > NormalizedMin(c);

    public static uint NormalizedMin(HidValueCap c) => c.LogicalMin < 0 ? 0u : (uint)c.LogicalMin;

    /// <summary>A logical maximum that fills the field arrives sign-extended (negative, e.g. -1 for 0xFFFFFFFF).
    /// Only then is the true maximum the largest value the field can hold. A non-negative maximum is taken as is,
    /// even when it is not above the minimum (that range is simply unusable).</summary>
    public static uint NormalizedMax(HidValueCap c)
    {
        if (c.LogicalMax >= 0) return (uint)c.LogicalMax;
        return c.BitSize >= 32 ? uint.MaxValue : (1u << c.BitSize) - 1u;
    }
}
