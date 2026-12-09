namespace ApplDispl.Core.Hid;

/// <summary>One HID feature "value" capability, as reported by the device's report descriptor.</summary>
public sealed record HidValueCap(
    ushort UsagePage,
    ushort Usage,
    byte ReportId,
    ushort BitSize,
    ushort ReportCount,
    int LogicalMin,
    int LogicalMax,
    ushort LinkCollection);

/// <summary>What we learned about one Apple HID interface by probing it (read-only).</summary>
public sealed record HidInterfaceInfo(
    string Path,
    ushort VendorId,
    ushort ProductId,
    string? ProductString,
    ushort TopUsagePage,
    ushort TopUsage,
    ushort InputReportBytes,
    ushort FeatureReportBytes,
    IReadOnlyList<HidValueCap> FeatureValueCaps,
    bool OpenedWithFullAccess);
