namespace FactoryGuard.Application.Interfaces;

public record TelemetryInput(
    string PlcNodeId,
    double TemperatureC,
    double VibrationMmS,
    double MotorRpm,
    double PressureBar
);

public record PredictiveResult(
    double HealthScore,
    bool IsAnomaly,
    string Severity,
    string AiActionPlan
);

public interface IPredictiveMaintenanceService
{
    Task<PredictiveResult> EvaluateTelemetryAsync(TelemetryInput input, CancellationToken cancellationToken = default);
}
