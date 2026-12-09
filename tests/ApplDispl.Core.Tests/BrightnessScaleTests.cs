using ApplDispl.Core.Brightness;

namespace ApplDispl.Core.Tests;

public class BrightnessScaleTests
{
    [Theory]
    [InlineData(400u, 400u, 60000u, 0)]
    [InlineData(60000u, 400u, 60000u, 100)]
    [InlineData(30200u, 400u, 60000u, 50)]
    [InlineData(0u, 0u, 255u, 0)]
    [InlineData(255u, 0u, 255u, 100)]
    public void ToPercent_maps_range_linearly(uint raw, uint min, uint max, int expected) =>
        Assert.Equal(expected, BrightnessScale.ToPercent(raw, min, max));

    [Fact]
    public void ToPercent_clamps_values_outside_the_range()
    {
        Assert.Equal(0, BrightnessScale.ToPercent(10, 400, 60000));
        Assert.Equal(100, BrightnessScale.ToPercent(70000, 400, 60000));
    }

    [Fact]
    public void ToPercent_handles_degenerate_range() => Assert.Equal(0, BrightnessScale.ToPercent(5, 10, 10));

    [Theory]
    [InlineData(0, 400u, 60000u, 400u)]
    [InlineData(100, 400u, 60000u, 60000u)]
    [InlineData(50, 0u, 255u, 128u)]
    public void ToRaw_maps_percent_to_range(int percent, uint min, uint max, uint expected) =>
        Assert.Equal(expected, BrightnessScale.ToRaw(percent, min, max));

    [Fact]
    public void ToRaw_clamps_percent()
    {
        Assert.Equal(400u, BrightnessScale.ToRaw(-20, 400, 60000));
        Assert.Equal(60000u, BrightnessScale.ToRaw(250, 400, 60000));
    }

    [Fact]
    public void Roundtrip_stays_within_one_percent_for_every_value()
    {
        for (int p = 0; p <= 100; p++)
        {
            uint raw = BrightnessScale.ToRaw(p, 0, 1023);
            Assert.Equal(p, BrightnessScale.ToPercent(raw, 0, 1023));
        }
    }
}
