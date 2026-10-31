namespace MyServer.Models;

public class Bug
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = "low"; // low | medium | critical
    public string Status { get; set; } = "open";   // open | resolved
}
