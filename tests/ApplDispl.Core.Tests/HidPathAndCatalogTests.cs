using ApplDispl.Core.Catalog;
using ApplDispl.Core.Hid;

namespace ApplDispl.Core.Tests;

public class HidPathAndCatalogTests
{
    private const string CinemaPath = @"\\?\hid#vid_05ac&pid_9236#9&24558be9&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
    private const string StudioPath = @"\\?\HID#VID_05AC&PID_1114&MI_07#a&1b2c3d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";

    [Fact]
    public void Parses_vendor_and_product_ids_case_insensitively()
    {
        Assert.True(HidPath.TryParseIds(CinemaPath, out var vid, out var pid));
        Assert.Equal(0x05AC, vid);
        Assert.Equal(0x9236, pid);

        Assert.True(HidPath.TryParseIds(StudioPath, out vid, out pid));
        Assert.Equal(0x1114, pid);
    }

    [Fact]
    public void Rejects_paths_without_ids()
    {
        Assert.False(HidPath.TryParseIds(@"\\?\hid#nothing", out _, out _));
        Assert.False(HidPath.TryParseIds("vid_05a", out _, out _));
    }

    [Fact]
    public void Recognises_apple_paths_only()
    {
        Assert.True(HidPath.IsApple(CinemaPath));
        Assert.False(HidPath.IsApple(@"\\?\hid#vid_046d&pid_c52b#7&1&0&0000#{x}"));
    }

    [Fact]
    public void Reads_composite_interface_number()
    {
        Assert.Equal(7, HidPath.GetInterfaceNumber(StudioPath));
        Assert.Null(HidPath.GetInterfaceNumber(CinemaPath));
    }

    [Fact]
    public void Catalogue_has_unique_product_ids()
    {
        var dupes = DisplayCatalog.All.GroupBy(m => m.ProductId).Where(g => g.Count() > 1).ToList();
        Assert.Empty(dupes);
    }

    [Fact]
    public void Only_the_tested_display_is_marked_as_verified()
    {
        var verified = DisplayCatalog.All.Where(m => m.Verification == Verification.VerifiedOnHardware).ToList();
        var single = Assert.Single(verified);
        Assert.Equal(0x9236, single.ProductId);
    }

    [Theory]
    [InlineData(0x9236, DisplayGeneration.Legacy)]
    [InlineData(0x1114, DisplayGeneration.StudioDisplay)]
    [InlineData(0x9243, DisplayGeneration.ProDisplayXdr)]
    public void Looks_up_models_by_product_id(int pid, DisplayGeneration generation)
    {
        var model = DisplayCatalog.TryGet((ushort)pid);
        Assert.NotNull(model);
        Assert.Equal(generation, model!.Generation);
    }

    [Fact]
    public void Unknown_product_id_returns_null() => Assert.Null(DisplayCatalog.TryGet(0xFFFF));
}
