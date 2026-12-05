using Hotel.Core.Enums;
using Hotel.Data;
using Hotel.Services.ImportExport;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.ImportExport;

public sealed class ImportExportServiceTests
{
    [Fact]
    public async Task ExportAsync_UsersCsv_ReturnsBytes()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.AppUsers.Add(new Hotel.Core.Entities.AppUser
        {
            FullName = "Admin",
            Email = "admin@example.com",
            PasswordHash = "hash",
            Role = Hotel.Core.Enums.UserRole.Admin,
            IsActive = true
        });
        await db.SaveChangesAsync();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);

        byte[] bytes = await service.ExportAsync(ExportDataset.Users, ExportFormat.Csv);

        string csv = System.Text.Encoding.UTF8.GetString(bytes);
        Assert.Contains("Id,Email,FullName,Role,IsActive", csv);
        Assert.DoesNotContain("hash", csv);
    }

    [Fact]
    public async Task ExportAsync_PaymentsJson_ReturnsBytes()
    {
        using AppDbContext db = TestDbFactory.Create();
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys=OFF;");
        db.Payments.Add(new Hotel.Core.Entities.Payment
        {
            ReservationId = 1,
            Amount = 100m,
            Method = Hotel.Core.Enums.PaymentMethod.Cash,
            Note = "PAY-001",
            PaidAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);

        byte[] bytes = await service.ExportAsync(ExportDataset.Payments, ExportFormat.Csv);

        Assert.NotEmpty(bytes);
        string content = System.Text.Encoding.UTF8.GetString(bytes);
        Assert.Contains("Id,ReservationId,Amount,Method,PaidAt,Note", content);
    }

    [Fact]
    public async Task ExportAsync_EmptyDataset_ReturnsHeaderOnly()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);

        byte[] bytes = await service.ExportAsync(ExportDataset.Customers, ExportFormat.Csv);

        string csv = System.Text.Encoding.UTF8.GetString(bytes).Trim();
        Assert.Equal("Id,FirstName,LastName,Email,Phone,Address,IdentityUserId,CreatedAt", csv);
    }

    [Fact]
    public async Task ExportAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);
        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ExportAsync(ExportDataset.Users, ExportFormat.Csv, cts.Token));
    }
}


