using ApplDispl.Core.Brightness;
using ApplDispl.Core.Catalog;
using ApplDispl.Core.Hid;
using ApplDispl.Core.Session;

const string Usage = """
    appldispl - control Apple displays from Windows

    Commands:
      probe              List every Apple HID interface and its feature capabilities (read-only).
      get                Show the current brightness of each display (read-only).
      set <0-100>        Set the brightness of every detected display. WRITES to the display.
      hold               Keep each display's HID interface open until Ctrl+C
                         (works around stuttering USB audio on some displays).
    """;

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    Console.WriteLine(Usage);
    return args.Length == 0 ? 1 : 0;
}

switch (args[0].ToLowerInvariant())
{
    case "probe": return Probe();
    case "get": return Get();
    case "set":
        if (args.Length < 2 || !int.TryParse(args[1], out int pct) || pct is < 0 or > 100)
        {
            Console.Error.WriteLine("set needs a percentage from 0 to 100.");
            return 1;
        }
        return Set(pct);
    case "hold": return await Hold();
    default:
        Console.Error.WriteLine("Unknown command: " + args[0]);
        Console.Error.WriteLine(Usage);
        return 1;
}

static int Probe()
{
    int shown = 0;
    foreach (var path in HidEnumerator.EnumerateApplePaths())
    {
        var info = HidEnumerator.Probe(path);
        if (info == null) { Console.WriteLine($"{path}\n  (could not be probed)\n"); continue; }
        var model = DisplayCatalog.TryGet(info.ProductId);
        var cap = BrightnessCapSelector.Select(info.FeatureValueCaps);

        // Hide plain keyboards/mice unless they are displays or expose feature values.
        if (model == null && cap == null && info.FeatureValueCaps.Count == 0) continue;

        shown++;
        Console.WriteLine(path);
        Console.WriteLine($"  PID 0x{info.ProductId:X4}  {(model?.Name ?? "(not in catalogue)")}" +
                          (model != null ? $"  [{model.Verification}]" : ""));
        Console.WriteLine($"  product string: {info.ProductString ?? "-"}   top-level usage: 0x{info.TopUsagePage:X4}/0x{info.TopUsage:X4}   " +
                          $"feature report bytes: {info.FeatureReportBytes}   full access: {info.OpenedWithFullAccess}");
        foreach (var c in info.FeatureValueCaps)
        {
            bool isBright = ReferenceEquals(c, cap);
            Console.WriteLine($"    feature: page 0x{c.UsagePage:X4} usage 0x{c.Usage:X4} report 0x{c.ReportId:X2} " +
                              $"{c.BitSize}-bit x{c.ReportCount} range {c.LogicalMin}..{c.LogicalMax}{(isBright ? "   <== brightness" : "")}");
        }
        Console.WriteLine();
    }
    if (shown == 0) Console.WriteLine("No Apple display HID interfaces found.");
    return 0;
}

static List<BrightnessControl> OpenDisplays()
{
    var list = new List<BrightnessControl>();
    foreach (var path in HidEnumerator.EnumerateApplePaths())
    {
        var info = HidEnumerator.Probe(path);
        if (info == null) continue;
        var ctl = BrightnessControl.TryOpen(info);
        if (ctl != null) list.Add(ctl);
    }
    return list;
}

static int Get()
{
    var displays = OpenDisplays();
    if (displays.Count == 0) { Console.WriteLine("No controllable Apple display found."); return 1; }
    foreach (var d in displays)
    {
        using (d)
        {
            var name = DisplayCatalog.TryGet(d.Info.ProductId)?.Name ?? $"Apple display 0x{d.Info.ProductId:X4}";
            Console.WriteLine($"{name}: raw {d.GetRaw()} of {d.MinRaw}..{d.MaxRaw} ({d.BitSize}-bit) = {d.GetPercent()}%");
        }
    }
    return 0;
}

static int Set(int percent)
{
    var displays = OpenDisplays();
    if (displays.Count == 0) { Console.WriteLine("No controllable Apple display found."); return 1; }
    foreach (var d in displays)
    {
        using (d)
        {
            d.SetPercent(percent);
            Console.WriteLine($"0x{d.Info.ProductId:X4}: set to {percent}% (now reads {d.GetPercent()}%).");
        }
    }
    return 0;
}

static async Task<int> Hold()
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
    using var keeper = new HandleKeeper(m => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {m}"));
    keeper.Start();
    Console.WriteLine("Holding display HID interfaces open. Ctrl+C to stop.");
    try { await Task.Delay(Timeout.Infinite, cts.Token); } catch (OperationCanceledException) { }
    return 0;
}
