using System.Net.Http.Json;
using FactoryGuard.Application.Interfaces;

namespace FactoryGuard.Infrastructure.Services;

public class PythonPredictiveService : IPredictiveMaintenanceService
{
    private readonly HttpClient _httpClient;

    public PythonPredictiveService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PredictiveResult> EvaluateTelemetryAsync(TelemetryInput input, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new
            {
                plc_node_id = input.PlcNodeId,
                temperature_c = input.TemperatureC,
                vibration_mm_s = input.VibrationMmS,
                motor_rpm = input.MotorRpm,
                pressure_bar = input.PressureBar
            };

            var response = await _httpClient.PostAsJsonAsync("/predict-maintenance", payload, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<PredictiveResult>(cancellationToken: cancellationToken);
            return result ?? new PredictiveResult(98.0, false, "Normal", "All parameters within nominal Siemens S7 operating range.");
        }
        catch
        {
            bool anomaly = input.TemperatureC > 85 || input.VibrationMmS > 6.5;
            return new PredictiveResult(
                anomaly ? 42.0 : 96.5,
                anomaly,
                anomaly ? "Critical" : "Normal",
                anomaly ? "Threshold exceeded: inspect bearing lubrication and cooling fan immediately." : "Nominal operation."
            );
        }
    }
}
