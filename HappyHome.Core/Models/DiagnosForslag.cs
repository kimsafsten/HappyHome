namespace HappyHome.Core.Models;

public class DiagnosForslag
{
    public int Id { get; set; }
    public int KonsultationId { get; set; }
    public string Diagnos { get; set; } = string.Empty;
    public int Sannolikhet { get; set; }
    public string Motivering { get; set; } = string.Empty;
    public string? Rekommendation { get; set; }
    public DateTime Skapad { get; set; } = DateTime.UtcNow;

    public Konsultation? Konsultation { get; set; }
}
