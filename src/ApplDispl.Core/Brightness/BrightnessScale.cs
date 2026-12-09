namespace ApplDispl.Core.Brightness;

/// <summary>Linear mapping between a device's raw brightness range and 0..100 percent.</summary>
public static class BrightnessScale
{
    public static int ToPercent(uint raw, uint min, uint max)
    {
        if (max <= min) return 0;
        if (raw <= min) return 0;
        if (raw >= max) return 100;
        return (int)Math.Round((raw - (double)min) * 100.0 / (max - (double)min));
    }

    public static uint ToRaw(int percent, uint min, uint max)
    {
        percent = Math.Clamp(percent, 0, 100);
        if (max <= min) return min;
        return (uint)Math.Round(min + (max - (double)min) * percent / 100.0);
    }
}
