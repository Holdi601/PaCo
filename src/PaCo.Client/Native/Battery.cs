using System.Runtime.InteropServices;
using PaCo.Shared;

namespace PaCo.Client.Native;

/// <summary>Battery of a laptop (null on desktop PCs) – reported with every sync for the parents' device card.</summary>
internal static class Battery
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    public static BatteryStatus? Read()
    {
        try
        {
            if (!GetSystemPowerStatus(out var s)) return null;
            // 128 = no system battery, 255 = unknown; percent 255 = unknown.
            if (s.BatteryFlag is 128 or 255 || s.BatteryLifePercent > 100) return null;
            return new BatteryStatus { Percent = s.BatteryLifePercent, Charging = s.ACLineStatus == 1 };
        }
        catch (Exception)
        {
            return null;
        }
    }
}
