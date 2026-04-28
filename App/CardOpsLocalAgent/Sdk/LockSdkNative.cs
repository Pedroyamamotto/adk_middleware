using System.Runtime.InteropServices;
using System.Text;

namespace CardOpsLocalAgent.Sdk;

internal static class LockSdkNative
{
    private const string DllName = "LockSDK.dll";

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi, EntryPoint = "TP_Configuration")]
    internal static extern int TqConfig(int lockType);

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi, EntryPoint = "TP_MakeGuestCardEx2")]
    internal static extern int TqIssueGuestCardEx2(
        StringBuilder cardSnr,
        string roomNo,
        string checkinTime,
        string checkoutTime,
        int flags,
        int waitMs);

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi, EntryPoint = "TP_MakeGuestCardEx")]
    internal static extern int TqIssueGuestCardEx(
        StringBuilder cardSnr,
        string roomNo,
        string checkinTime,
        string checkoutTime,
        int flags);

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi, EntryPoint = "TP_CancelCardEx2")]
    internal static extern int TqCancelCardEx2(StringBuilder cardSnr, int waitMs);

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi, EntryPoint = "TP_CancelCard")]
    internal static extern int TqCancelCard(StringBuilder cardSnr);
}
