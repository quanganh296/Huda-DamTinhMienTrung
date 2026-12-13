using System.Runtime.InteropServices;

namespace HudaGoldenWind;

internal static class PowerManager
{
    [Flags]
    private enum ExecutionState : uint
    {
        EsAwayModeRequired = 0x00000040,
        EsContinuous = 0x80000000,
        EsDisplayRequired = 0x00000002,
        EsSystemRequired = 0x00000001
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern ExecutionState SetThreadExecutionState(ExecutionState esFlags);

    public static void PreventSleep(bool keepDisplayOn = true)
    {
        ExecutionState flags = ExecutionState.EsContinuous | ExecutionState.EsSystemRequired;
        if (keepDisplayOn)
        {
            flags |= ExecutionState.EsDisplayRequired;
        }

        _ = SetThreadExecutionState(flags);
    }

    public static void AllowSleep()
    {
        _ = SetThreadExecutionState(ExecutionState.EsContinuous);
    }
}
