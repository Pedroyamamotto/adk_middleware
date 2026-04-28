namespace CardOpsTrayAgent.Models;

public class CardWriterOptions
{
    public const string SectionName = "CardWriter";

    public string ExecutablePath { get; set; } = "CardWriterTester-Demo\\CardWriterTester.exe";
    public int CommandTimeoutSeconds { get; set; } = 150;
}
