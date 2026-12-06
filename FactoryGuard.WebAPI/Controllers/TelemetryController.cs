using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using FactoryGuard.Application.Interfaces;
using FactoryGuard.Domain.Entities;
using FactoryGuard.WebAPI.Hubs;

namespace FactoryGuard.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TelemetryController : ControllerBase
{
    private readonly IApplicationDbContext _context;
    private readonly IPredictiveMaintenanceService _mlService;
    private readonly IHubContext<HmiHub> _hubContext;

    public TelemetryController(
        IApplicationDbContext context,
        IPredictiveMaintenanceService mlService,
        IHubContext<HmiHub> hubContext)
    {
        _context = context;
        _mlService = mlService;
        _hubContext = hubContext;
    }

    public record SensorPayload(
        string PlcNodeId,
        double TemperatureC,
        double VibrationMmS,
        double MotorRpm,
        double PressureBar
    );

    [HttpPost("ingest")]
    public async Task<IActionResult> IngestTelemetry([FromBody] SensorPayload payload, CancellationToken ct)
    {
        var prediction = await _mlService.EvaluateTelemetryAsync(
            new TelemetryInput(payload.PlcNodeId, payload.TemperatureC, payload.VibrationMmS, payload.MotorRpm, payload.PressureBar),
            ct);

        var reading = new PlcSensorReading
        {
            PlcNodeId = payload.PlcNodeId,
            TemperatureC = Math.Round(payload.TemperatureC, 1),
            VibrationMmS = Math.Round(payload.VibrationMmS, 2),
            MotorRpm = Math.Round(payload.MotorRpm, 0),
            PressureBar = Math.Round(payload.PressureBar, 2),
            HealthScore = prediction.HealthScore,
            IsAnomaly = prediction.IsAnomaly
        };

        _context.SensorReadings.Add(reading);

        MaintenanceIncident? incident = null;
        if (prediction.IsAnomaly)
        {
            incident = new MaintenanceIncident
            {
                PlcNodeId = payload.PlcNodeId,
                Severity = prediction.Severity,
                TelemetrySnapshot = $"Temp: {reading.TemperatureC}°C | Vib: {reading.VibrationMmS} mm/s | RPM: {reading.MotorRpm} | Press: {reading.PressureBar} bar",
                AiActionPlan = prediction.AiActionPlan
            };
            _context.Incidents.Add(incident);
        }

        await _context.SaveChangesAsync(ct);

        // Broadcast live PLC telemetry and optional alarm to Web HMI via SignalR
        await _hubContext.Clients.All.SendAsync("PlcTelemetryUpdated", new
        {
            reading,
            incident
        }, ct);

        return Ok(new { reading, incident });
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardState()
    {
        var recentReadings = await _context.SensorReadings
            .OrderByDescending(r => r.RecordedAt)
            .Take(20)
            .ToListAsync();

        var incidents = await _context.Incidents
            .OrderByDescending(i => i.DetectedAt)
            .Take(15)
            .ToListAsync();

        return Ok(new { recentReadings, incidents });
    }

    [HttpPatch("incidents/{id:guid}/ack")]
    public async Task<IActionResult> AcknowledgeIncident(Guid id)
    {
        var incident = await _context.Incidents.FirstOrDefaultAsync(i => i.Id == id);
        if (incident == null) return NotFound();

        incident.Acknowledged = true;
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("IncidentAcknowledged", id);
        return Ok(incident);
    }
}
