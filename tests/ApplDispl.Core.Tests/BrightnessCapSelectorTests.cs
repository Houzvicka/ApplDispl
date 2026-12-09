using ApplDispl.Core.Brightness;
using ApplDispl.Core.Hid;

namespace ApplDispl.Core.Tests;

public class BrightnessCapSelectorTests
{
    private static HidValueCap Cap(ushort page, ushort usage, byte id = 1, ushort bits = 32, ushort count = 1,
        int min = 400, int max = 60000) => new(page, usage, id, bits, count, min, max, 0);

    [Fact]
    public void Prefers_standard_monitor_brightness_usage()
    {
        var other = Cap(0xFF00, 0x0001, max: 100000);
        var wanted = Cap(0x0082, 0x0010, id: 16, bits: 16, min: 0, max: 1023);
        Assert.Same(wanted, BrightnessCapSelector.Select(new[] { other, wanted }));
    }

    [Fact]
    public void Falls_back_to_apple_vendor_usage()
    {
        var wanted = Cap(0x8005, 0x1009);
        Assert.Same(wanted, BrightnessCapSelector.Select(new[] { Cap(0xFF00, 0x0001, max: 10), wanted }));
    }

    [Fact]
    public void Last_resort_accepts_single_value_with_brightness_like_range()
    {
        var wanted = Cap(0xFF00, 0x0042, max: 50000);
        Assert.Same(wanted, BrightnessCapSelector.Select(new[] { wanted }));
    }

    [Fact]
    public void Never_selects_sensor_or_preset_fields()
    {
        var sensor = Cap(0x0020, 0x030E, max: 10000);
        var preset = Cap(0xFF20, 0x0004, max: 60000);
        Assert.Null(BrightnessCapSelector.Select(new[] { sensor, preset }));
    }

    [Fact]
    public void Returns_null_for_array_fields_and_small_ranges()
    {
        var array = Cap(0xFF00, 0x0001, count: 10, max: 60000);
        var small = Cap(0xFF00, 0x0002, max: 100);
        Assert.Null(BrightnessCapSelector.Select(new[] { array, small }));
    }

    [Fact]
    public void Ignores_canonical_usage_with_unusable_range()
    {
        var broken = Cap(0x0082, 0x0010, bits: 16, min: 5, max: 5);
        var fallback = Cap(0x8005, 0x1009);
        Assert.Same(fallback, BrightnessCapSelector.Select(new[] { broken, fallback }));
    }

    [Fact]
    public void Sign_extended_32bit_maximum_is_normalised_to_field_maximum()
    {
        var cap = Cap(0x0082, 0x0010, bits: 32, min: 0, max: -1);
        Assert.Equal(uint.MaxValue, BrightnessCapSelector.NormalizedMax(cap));
        Assert.True(BrightnessCapSelector.HasUsableRange(cap));
    }

    [Fact]
    public void Sixteen_bit_negative_maximum_is_normalised_to_65535()
    {
        var cap = Cap(0x0082, 0x0010, bits: 16, min: 0, max: -1);
        Assert.Equal(65535u, BrightnessCapSelector.NormalizedMax(cap));
    }

    [Fact]
    public void Negative_minimum_is_clamped_to_zero()
    {
        var cap = Cap(0x0082, 0x0010, min: -5, max: 255, bits: 8);
        Assert.Equal(0u, BrightnessCapSelector.NormalizedMin(cap));
    }
}
