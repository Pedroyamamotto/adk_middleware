namespace CardWriterTester;

internal sealed class AppConfig
{
    public int PreferredLockType { get; set; } = 5; // lockType=5 (RF50)
    public int IssueFlags { get; set; } = 0;
    public int WaitMs { get; set; } = 5000;

    public string MasterCardNumber { get; set; } = string.Empty;
    public string MasterProjectCode { get; set; } = string.Empty;
    public int MasterSector { get; set; } = 1;
}
