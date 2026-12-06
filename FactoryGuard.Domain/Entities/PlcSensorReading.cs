namespace FactoryGuard.Domain.Entities;

public class PlcSensorReading
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PlcNodeId { get; set; } = "PLC-S7-1500-LINE1";
    public double TemperatureC { get; set; }
    public double VibrationMmS { get; set; }
    public double MotorRpm { get; set; }
    public double PressureBar { get; set; }
    public double HealthScore { get; set; } = 100.0;
    public bool IsAnomaly { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}
