// HidKeepAlive - minimal test tool.
// Reproduces ONLY what Brightness Controller does at USB level for an Apple Cinema Display:
//   find the display's HID interface, open it, keep an input-report read pending,
//   (optionally) poll the brightness feature report, re-open after resume / unplug.
// It never changes brightness and contains no audio code.
//
// Usage:  HidKeepAlive [--mode open|read|poll] [--pid 9236] [--interval 5] [--list]
//   open  : open the handle only, no pending read
//   read  : open + keep an async input-report read pending (default; what the original app does)
//   poll  : read + HidD_GetFeature(report 16) every --interval seconds (generates USB traffic)

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

const ushort AppleVid = 0x05AC;

string mode = "read";
ushort pid = 0x9236;
int interval = 5;
bool listOnly = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--mode": mode = args[++i].ToLowerInvariant(); break;
        case "--pid": pid = Convert.ToUInt16(args[++i], 16); break;
        case "--interval": interval = int.Parse(args[++i]); break;
        case "--list": listOnly = true; break;
        default:
            Console.WriteLine("Unknown argument: " + args[i]);
            return 1;
    }
}
if (mode is not ("open" or "read" or "poll"))
{
    Console.WriteLine("--mode must be open, read or poll");
    return 1;
}

if (listOnly)
{
    foreach (var p in Hid.EnumeratePaths())
        if (p.Contains("vid_05ac", StringComparison.OrdinalIgnoreCase))
            Console.WriteLine(p);
    return 0;
}

string needle = $"vid_{AppleVid:x4}&pid_{pid:x4}";
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

Log($"HidKeepAlive started: mode={mode}, device={needle}, interval={interval}s. Ctrl+C to stop.");

while (!cts.IsCancellationRequested)
{
    string? path = Hid.EnumeratePaths().FirstOrDefault(p => p.Contains(needle, StringComparison.OrdinalIgnoreCase));
    if (path == null)
    {
        Log("Display HID interface not present, retrying in 3 s...");
        await Delay(3, cts.Token);
        continue;
    }

    try
    {
        await RunSession(path, cts.Token);
    }
    catch (OperationCanceledException) { }
    catch (Exception ex)
    {
        Log("Session ended: " + ex.GetType().Name + ": " + ex.Message);
    }
    if (!cts.IsCancellationRequested)
    {
        Log("Will re-open in 2 s (device removed, resume from sleep, or error).");
        await Delay(2, cts.Token);
    }
}
Log("Stopped.");
return 0;

async Task RunSession(string path, CancellationToken ct)
{
    using SafeFileHandle h = Hid.CreateFile(path,
        Hid.GENERIC_READ | Hid.GENERIC_WRITE, Hid.FILE_SHARE_READ | Hid.FILE_SHARE_WRITE,
        IntPtr.Zero, Hid.OPEN_EXISTING, Hid.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
    if (h.IsInvalid)
        throw new IOException("CreateFile failed, Win32 error " + Marshal.GetLastWin32Error());

    Hid.GetCaps(h, out ushort inLen, out ushort featLen);
    Log($"Opened {path}\n         InputReportBytes={inLen}, FeatureReportBytes={featLen}");

    if (mode == "open")
    {
        // Hold the handle, but generate no traffic. Wake up periodically to notice removal.
        while (!ct.IsCancellationRequested)
        {
            await Delay(3, ct);
            if (!Hid.EnumeratePaths().Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)))
                throw new IOException("device interface disappeared");
        }
        return;
    }

    using var fs = new FileStream(h, FileAccess.ReadWrite, Math.Max((int)inLen, 1), isAsync: true);

    Task reader = Task.Run(async () =>
    {
        var buf = new byte[Math.Max((int)inLen, 1)];
        while (!ct.IsCancellationRequested)
        {
            int n = await fs.ReadAsync(buf, 0, buf.Length, ct);   // pending interrupt-IN read
            Log("Input report: " + BitConverter.ToString(buf, 0, Math.Min(n, 8)));
        }
    }, ct);

    Task poller = Task.CompletedTask;
    if (mode == "poll")
    {
        poller = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                var feat = new byte[Math.Max((int)featLen, 2)];
                feat[0] = 16;                                      // brightness report ID (read-only use)
                bool ok = Hid.HidD_GetFeature(h, feat, feat.Length);
                Log(ok ? $"Feature read OK (report 16): {BitConverter.ToString(feat, 0, Math.Min(feat.Length, 4))}"
                       : "Feature read failed, Win32 error " + Marshal.GetLastWin32Error());
                if (!ok) throw new IOException("feature read failed");
                await Delay(interval, ct);
            }
        }, ct);
    }

    await await Task.WhenAny(reader, poller);   // propagate first failure
}

static Task Delay(int seconds, CancellationToken ct) => Task.Delay(TimeSpan.FromSeconds(seconds), ct);
static void Log(string msg) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {msg}");

static class Hid
{
    public const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
    public const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2;
    public const uint OPEN_EXISTING = 3, FILE_FLAG_OVERLAPPED = 0x40000000;
    const uint DIGCF_PRESENT = 2, DIGCF_DEVICEINTERFACE = 0x10;

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out HIDP_CAPS caps);
    [DllImport("hid.dll", SetLastError = true)]
    public static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int len);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr hwnd, uint flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid g, uint index, ref SP_DEVICE_INTERFACE_DATA data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, uint size, out uint required, IntPtr info);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA { public uint cbSize; public Guid InterfaceClassGuid; public uint Flags; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
                      NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
                      NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    public static void GetCaps(SafeFileHandle h, out ushort inLen, out ushort featLen)
    {
        if (!HidD_GetPreparsedData(h, out IntPtr pd)) throw new IOException("HidD_GetPreparsedData failed");
        try
        {
            HidP_GetCaps(pd, out HIDP_CAPS caps);
            inLen = caps.InputReportByteLength;
            featLen = caps.FeatureReportByteLength;
        }
        finally { HidD_FreePreparsedData(pd); }
    }

    public static List<string> EnumeratePaths()
    {
        var result = new List<string>();
        HidD_GetHidGuid(out Guid guid);
        IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (set == new IntPtr(-1)) return result;
        try
        {
            for (uint i = 0; ; i++)
            {
                var data = new SP_DEVICE_INTERFACE_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data)) break;
                SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out uint needed, IntPtr.Zero);
                IntPtr detail = Marshal.AllocHGlobal((int)needed);
                try
                {
                    // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W: 8 on x64, 6 on x86
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(set, ref data, detail, needed, out _, IntPtr.Zero))
                    {
                        string? p = Marshal.PtrToStringUni(detail + 4);
                        if (p != null) result.Add(p);
                    }
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return result;
    }
}
