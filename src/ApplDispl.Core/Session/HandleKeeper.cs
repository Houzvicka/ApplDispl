using ApplDispl.Core.Brightness;
using ApplDispl.Core.Catalog;
using ApplDispl.Core.Hid;
using ApplDispl.Core.Native;
using Microsoft.Win32.SafeHandles;

namespace ApplDispl.Core.Session;

/// <summary>Keeps the HID interface of every attached Apple display open for as long as it runs.
///
/// Why: on the 24-inch LED Cinema Display (PID 0x9236) the display's USB speakers stutter unless some program holds
/// the display's HID interface open. Holding the handle with no further traffic was enough in our test; disabling
/// USB selective suspend was not. The mechanism is not yet understood. See docs/findings.md.
///
/// It re-opens interfaces after the display is unplugged or the PC resumes from sleep.</summary>
public sealed class HandleKeeper : IDisposable
{
    private readonly Dictionary<string, SafeFileHandle> _held = new(StringComparer.OrdinalIgnoreCase);
    private readonly Action<string>? _log;
    private readonly TimeSpan _interval;
    private readonly CancellationTokenSource _cts = new();
    private Task? _loop;

    public HandleKeeper(Action<string>? log = null, TimeSpan? interval = null)
    {
        _log = log;
        _interval = interval ?? TimeSpan.FromSeconds(3);
    }

    public int HeldCount { get { lock (_held) return _held.Count; } }

    public void Start() => _loop ??= Task.Run(() => RunAsync(_cts.Token));

    private async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { Tick(); }
            catch (Exception ex) { _log?.Invoke("Scan failed: " + ex.GetType().Name + ": " + ex.Message); }
            try { await Task.Delay(_interval, ct); } catch (OperationCanceledException) { }
        }
    }

    /// <summary>One scan: drop dead or vanished handles, open any display interface we are not holding yet.</summary>
    public void Tick()
    {
        var present = new HashSet<string>(HidEnumerator.EnumerateApplePaths(), StringComparer.OrdinalIgnoreCase);

        lock (_held)
        {
            foreach (var path in _held.Keys.ToList())
            {
                if (!present.Contains(path) || !IsAlive(_held[path]))
                {
                    _held[path].Dispose();
                    _held.Remove(path);
                    _log?.Invoke("Released " + path);
                }
            }

            foreach (var path in present)
            {
                if (_held.ContainsKey(path) || !ShouldHold(path)) continue;
                var h = HidEnumerator.Open(path, HidNative.GenericRead | HidNative.GenericWrite, HidNative.FileFlagOverlapped);
                if (h.IsInvalid) { h.Dispose(); continue; }
                _held[path] = h;
                _log?.Invoke("Holding " + path);
            }
        }
    }

    private static bool ShouldHold(string path)
    {
        if (!HidPath.TryParseIds(path, out _, out var pid)) return false;
        if (DisplayCatalog.TryGet(pid) != null) return true;

        // Unknown Apple product: only hold it if it really is a display (has a brightness control).
        var info = HidEnumerator.Probe(path);
        return info != null && BrightnessCapSelector.Select(info.FeatureValueCaps) != null;
    }

    private static bool IsAlive(SafeFileHandle h)
    {
        var attr = new HidNative.HiddAttributes { Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<HidNative.HiddAttributes>() };
        return !h.IsInvalid && !h.IsClosed && HidNative.HidD_GetAttributes(h, ref attr);
    }

    public void Dispose()
    {
        _cts.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(2)); } catch { /* shutting down */ }
        lock (_held)
        {
            foreach (var h in _held.Values) h.Dispose();
            _held.Clear();
        }
        _cts.Dispose();
    }
}
