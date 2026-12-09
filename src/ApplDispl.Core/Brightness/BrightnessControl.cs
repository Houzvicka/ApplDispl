using ApplDispl.Core.Hid;
using ApplDispl.Core.Native;
using Microsoft.Win32.SafeHandles;

namespace ApplDispl.Core.Brightness;

/// <summary>Reads and writes the brightness of one Apple display over its USB HID interface.
/// Values are encoded and decoded by the Windows HID parser, so any field width (8, 16 or 32 bit) works.
/// The handle is kept open for the lifetime of the object.</summary>
public sealed class BrightnessControl : IDisposable
{
    private readonly SafeFileHandle _handle;
    private readonly IntPtr _preparsed;
    private readonly HidValueCap _cap;
    private readonly int _featureLength;

    public HidInterfaceInfo Info { get; }
    public uint MinRaw { get; }
    public uint MaxRaw { get; }
    public ushort BitSize => _cap.BitSize;

    private BrightnessControl(HidInterfaceInfo info, SafeFileHandle handle, IntPtr preparsed, HidValueCap cap, int featureLength)
    {
        Info = info;
        _handle = handle;
        _preparsed = preparsed;
        _cap = cap;
        _featureLength = featureLength;
        MinRaw = BrightnessCapSelector.NormalizedMin(cap);
        MaxRaw = BrightnessCapSelector.NormalizedMax(cap);
    }

    /// <summary>Opens the interface for brightness control, or returns null if it has no brightness control
    /// or cannot be opened for reading and writing.</summary>
    public static BrightnessControl? TryOpen(HidInterfaceInfo info)
    {
        var cap = BrightnessCapSelector.Select(info.FeatureValueCaps);
        if (cap == null || info.FeatureReportBytes == 0) return null;

        SafeFileHandle h = HidEnumerator.Open(info.Path, HidNative.GenericRead | HidNative.GenericWrite, 0);
        if (h.IsInvalid) { h.Dispose(); return null; }
        if (!HidNative.HidD_GetPreparsedData(h, out IntPtr prep)) { h.Dispose(); return null; }
        return new BrightnessControl(info, h, prep, cap, info.FeatureReportBytes);
    }

    public uint GetRaw()
    {
        var buf = NewReport();
        if (!HidNative.HidD_GetFeature(_handle, buf, buf.Length))
            throw new IOException("HidD_GetFeature failed (Win32 error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ").");
        int status = HidNative.HidP_GetUsageValue(HidNative.ReportType.Feature, _cap.UsagePage, _cap.LinkCollection,
            _cap.Usage, out uint value, _preparsed, buf, buf.Length);
        if (status != HidNative.HidpStatusSuccess) throw new IOException("HidP_GetUsageValue failed: 0x" + status.ToString("X8"));
        return value;
    }

    /// <summary>Writes a raw brightness value, clamped to the device range. Reads the current report first so other
    /// fields in the same report are preserved.</summary>
    public void SetRaw(uint raw)
    {
        raw = Math.Clamp(raw, MinRaw, MaxRaw);
        var buf = NewReport();
        if (!HidNative.HidD_GetFeature(_handle, buf, buf.Length))
            throw new IOException("HidD_GetFeature failed before write.");
        int status = HidNative.HidP_SetUsageValue(HidNative.ReportType.Feature, _cap.UsagePage, _cap.LinkCollection,
            _cap.Usage, raw, _preparsed, buf, buf.Length);
        if (status != HidNative.HidpStatusSuccess) throw new IOException("HidP_SetUsageValue failed: 0x" + status.ToString("X8"));
        if (!HidNative.HidD_SetFeature(_handle, buf, buf.Length))
            throw new IOException("HidD_SetFeature failed.");
    }

    public int GetPercent() => BrightnessScale.ToPercent(GetRaw(), MinRaw, MaxRaw);

    public void SetPercent(int percent) => SetRaw(BrightnessScale.ToRaw(percent, MinRaw, MaxRaw));

    private byte[] NewReport()
    {
        var buf = new byte[_featureLength];
        buf[0] = _cap.ReportId;
        return buf;
    }

    public void Dispose()
    {
        if (_preparsed != IntPtr.Zero) HidNative.HidD_FreePreparsedData(_preparsed);
        _handle.Dispose();
    }
}
