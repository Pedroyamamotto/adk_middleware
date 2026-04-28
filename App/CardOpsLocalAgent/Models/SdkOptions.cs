namespace CardOpsLocalAgent.Models;

public class SdkOptions
{
    public const string SectionName = "Sdk";

    public int LockType { get; set; } = 4;
    public int IssueFlags { get; set; } = 0;
    public int WaitMs { get; set; } = 5000;

    public string MasterCardNumber { get; set; } = string.Empty;
    public string MasterProjectCode { get; set; } = string.Empty;
    public int MasterSector { get; set; } = 1;
}
