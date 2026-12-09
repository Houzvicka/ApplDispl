namespace ApplDispl.Core.Catalog;

public enum DisplayGeneration
{
    /// <summary>Unrecognised Apple USB device that exposes a brightness control.</summary>
    Unknown,
    /// <summary>Cinema Display / Thunderbolt Display era: USB HID brightness, usually over a DisplayPort/Thunderbolt cable plus a separate USB cable.</summary>
    Legacy,
    /// <summary>Studio Display family (USB-C / Thunderbolt 3).</summary>
    StudioDisplay,
    /// <summary>Pro Display XDR (needs WinUSB on Windows; not yet supported by this project).</summary>
    ProDisplayXdr,
}

/// <summary>How well we know a catalogue entry.</summary>
public enum Verification
{
    /// <summary>Confirmed on hardware by this project.</summary>
    VerifiedOnHardware,
    /// <summary>Taken from the product-ID list of the recovered Brightness Controller 1.4.4 / 1.5.7 installers. Not yet confirmed by us.</summary>
    FromLegacyAppList,
    /// <summary>Taken from the public documentation of Studio-Brightness-PlusPlus / NitTray. Not yet confirmed by us.</summary>
    FromCommunityProjects,
}

public sealed record DisplayModel(ushort ProductId, string Name, DisplayGeneration Generation, Verification Verification);

public static class DisplayCatalog
{
    public static readonly IReadOnlyList<DisplayModel> All = new DisplayModel[]
    {
        // Legacy generation. 0x9236 is the 24-inch LED Cinema Display we tested; the rest come from the old
        // Brightness Controller product-ID list. Their exact marketing names are not assigned until someone confirms them.
        new(0x9236, "Apple LED Cinema Display (24-inch)", DisplayGeneration.Legacy, Verification.VerifiedOnHardware),
        new(0x9227, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9227)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9226, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9226)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9223, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9223)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9222, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9222)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9221, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9221)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x921E, "Apple Cinema / Thunderbolt Display (legacy, PID 0x921E)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x921C, "Apple Cinema / Thunderbolt Display (legacy, PID 0x921C)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9219, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9219)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9218, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9218)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9217, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9217)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),
        new(0x9216, "Apple Cinema / Thunderbolt Display (legacy, PID 0x9216)", DisplayGeneration.Legacy, Verification.FromLegacyAppList),

        // Current generation, per the Studio-Brightness-PlusPlus and NitTray documentation.
        new(0x1114, "Apple Studio Display", DisplayGeneration.StudioDisplay, Verification.FromCommunityProjects),
        new(0x1118, "Apple Studio Display (2nd generation)", DisplayGeneration.StudioDisplay, Verification.FromCommunityProjects),
        new(0x1116, "Apple Studio Display XDR", DisplayGeneration.StudioDisplay, Verification.FromCommunityProjects),
        new(0x9243, "Apple Pro Display XDR", DisplayGeneration.ProDisplayXdr, Verification.FromCommunityProjects),
    };

    public static DisplayModel? TryGet(ushort productId) => All.FirstOrDefault(m => m.ProductId == productId);
}
