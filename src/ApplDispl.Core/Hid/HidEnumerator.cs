using System.Runtime.InteropServices;
using System.Text;
using ApplDispl.Core.Native;
using Microsoft.Win32.SafeHandles;

namespace ApplDispl.Core.Hid;

/// <summary>Finds Apple HID interfaces and reads their capabilities. Probing is read-only: nothing is written to a device.</summary>
public static class HidEnumerator
{
    public static IReadOnlyList<string> EnumeratePaths()
    {
        var result = new List<string>();
        HidNative.HidD_GetHidGuid(out Guid guid);
        IntPtr set = HidNative.SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero,
            HidNative.DigcfPresent | HidNative.DigcfDeviceInterface);
        if (set == new IntPtr(-1)) return result;
        try
        {
            for (uint i = 0; ; i++)
            {
                var data = new HidNative.SpDeviceInterfaceData { cbSize = (uint)Marshal.SizeOf<HidNative.SpDeviceInterfaceData>() };
                if (!HidNative.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data)) break;
                HidNative.SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out uint needed, IntPtr.Zero);
                IntPtr detail = Marshal.AllocHGlobal((int)needed);
                try
                {
                    // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W: 8 on x64, 6 on x86.
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (HidNative.SetupDiGetDeviceInterfaceDetail(set, ref data, detail, needed, out _, IntPtr.Zero))
                    {
                        string? p = Marshal.PtrToStringUni(detail + 4);
                        if (p != null) result.Add(p);
                    }
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { HidNative.SetupDiDestroyDeviceInfoList(set); }
        return result;
    }

    public static IEnumerable<string> EnumerateApplePaths() => EnumeratePaths().Where(HidPath.IsApple);

    /// <summary>Opens the interface just long enough to read its report-descriptor capabilities.
    /// Returns null if it cannot be opened at all.</summary>
    public static HidInterfaceInfo? Probe(string path)
    {
        if (!HidPath.TryParseIds(path, out var vid, out var pid)) return null;

        bool full = true;
        using SafeFileHandle h = Open(path, HidNative.GenericRead | HidNative.GenericWrite, 0);
        SafeFileHandle handle = h;
        SafeFileHandle? fallback = null;
        if (handle.IsInvalid)
        {
            // Exclusive system-owned interfaces (keyboards, ...) refuse read/write; zero access still allows queries.
            fallback = Open(path, 0, 0);
            handle = fallback;
            full = false;
        }
        try
        {
            if (handle.IsInvalid) return null;
            return ReadInfo(handle, path, vid, pid, full);
        }
        finally { fallback?.Dispose(); }
    }

    internal static SafeFileHandle Open(string path, uint access, uint flags) =>
        HidNative.CreateFile(path, access, HidNative.FileShareRead | HidNative.FileShareWrite, IntPtr.Zero,
            HidNative.OpenExisting, flags, IntPtr.Zero);

    internal static HidInterfaceInfo? ReadInfo(SafeFileHandle handle, string path, ushort vid, ushort pid, bool full)
    {
        if (!HidNative.HidD_GetPreparsedData(handle, out IntPtr prep)) return null;
        try
        {
            if (HidNative.HidP_GetCaps(prep, out var caps) != HidNative.HidpStatusSuccess) return null;
            return new HidInterfaceInfo(path, vid, pid, ReadProductString(handle), caps.UsagePage, caps.Usage,
                caps.InputReportByteLength, caps.FeatureReportByteLength, ReadFeatureValueCaps(prep, caps), full);
        }
        finally { HidNative.HidD_FreePreparsedData(prep); }
    }

    internal static IReadOnlyList<HidValueCap> ReadFeatureValueCaps(IntPtr prep, HidNative.HidpCaps caps)
    {
        ushort n = caps.NumberFeatureValueCaps;
        if (n == 0) return Array.Empty<HidValueCap>();
        var raw = new HidNative.HidpValueCaps[n];
        if (HidNative.HidP_GetValueCaps(HidNative.ReportType.Feature, raw, ref n, prep) != HidNative.HidpStatusSuccess)
            return Array.Empty<HidValueCap>();
        var list = new List<HidValueCap>(n);
        for (int i = 0; i < n; i++)
        {
            var c = raw[i];
            list.Add(new HidValueCap(c.UsagePage, c.UsageMin, c.ReportID, c.BitSize, c.ReportCount,
                c.LogicalMin, c.LogicalMax, c.LinkCollection));
        }
        return list;
    }

    private static string? ReadProductString(SafeFileHandle handle)
    {
        var buf = new byte[256];
        if (!HidNative.HidD_GetProductString(handle, buf, buf.Length)) return null;
        string s = Encoding.Unicode.GetString(buf).TrimEnd('\0');
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }
}
