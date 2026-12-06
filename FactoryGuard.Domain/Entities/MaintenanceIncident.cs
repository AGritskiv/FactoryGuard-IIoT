namespace FactoryGuard.Domain.Entities;

public class MaintenanceIncident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PlcNodeId { get; set; } = string.Empty;
    public string Severity { get; set; } = "Warning"; // Warning, Critical
    public string TelemetrySnapshot { get; set; } = string.Empty;
    public string AiActionPlan { get; set; } = string.Empty;
    public bool Acknowledged { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}
