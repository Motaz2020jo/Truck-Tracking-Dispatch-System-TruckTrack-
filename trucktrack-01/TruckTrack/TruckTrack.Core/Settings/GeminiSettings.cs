namespace TruckTrack.Core.Settings;

public class GeminiSettings
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 25;
    public double MinConfidence { get; set; } = 0.65;
    public long MaxImageBytes { get; set; } = 10 * 1024 * 1024;
    public int QueueCapacity { get; set; } = 200;
}