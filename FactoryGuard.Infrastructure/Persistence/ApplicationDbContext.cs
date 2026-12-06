using Microsoft.EntityFrameworkCore;
using FactoryGuard.Application.Interfaces;
using FactoryGuard.Domain.Entities;

namespace FactoryGuard.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<PlcSensorReading> SensorReadings => Set<PlcSensorReading>();
    public DbSet<MaintenanceIncident> Incidents => Set<MaintenanceIncident>();
}
