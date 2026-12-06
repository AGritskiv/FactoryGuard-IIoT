using Microsoft.EntityFrameworkCore;
using FactoryGuard.Domain.Entities;

namespace FactoryGuard.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<PlcSensorReading> SensorReadings { get; }
    DbSet<MaintenanceIncident> Incidents { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
