using Hotel.Core.Enums;
using Hotel.Core.Models.ImportExport;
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

    [Fact]
    public async Task ImportAsync_ValidRows_CommitsOnlyValidRows()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);
        string csv = "FirstName,LastName,Email,Phone,Address,IdentityUserId,CreatedAt\n" +
                     "Sara,Alaoui,sara@example.com,0600000001,Rabat,id-1,2026-01-01T10:00:00.0000000Z\n" +
                     "Firas,Bennani,firas@example.com,0600000002,Fes,id-2,2026-01-02T10:00:00.0000000Z\n" +
                     "Bilal,,bilal@example.com,0600000003,Meknes,id-3,2026-01-03T10:00:00.0000000Z\n";
        using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes(csv));

        ImportResult result = await service.ImportAsync(ImportDataset.Customers, ExportFormat.Csv, stream);

        Assert.Equal(3, result.TotalRows);
        Assert.Equal(2, result.ImportedRows);
        Assert.Single(result.Errors);
        Assert.Equal(2, await db.Customers.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_InvalidDate_AddsRowError()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);
        string csv = "FirstName,LastName,Email,Phone,Address,IdentityUserId,CreatedAt\n" +
                     "Sara,Alaoui,sara@example.com,0600000001,Rabat,id-1,not-a-date\n";
        using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes(csv));

        ImportResult result = await service.ImportAsync(ImportDataset.Customers, ExportFormat.Csv, stream);

        Assert.Equal(1, result.TotalRows);
        Assert.Equal(0, result.ImportedRows);
        ImportError error = Assert.Single(result.Errors);
        Assert.Equal(2, error.RowNumber);
        Assert.Equal("CreatedAt", error.Column);
        Assert.Equal(0, await db.Customers.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_DuplicateEmail_AddsRowError()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);
        string csv = "FirstName,LastName,Email,Phone,Address,IdentityUserId,CreatedAt\n" +
                     "Sara,Alaoui,sara@example.com,0600000001,Rabat,id-1,2026-01-01T10:00:00.0000000Z\n" +
                     "Firas,Bennani,SARA@example.com,0600000002,Fes,id-2,2026-01-02T10:00:00.0000000Z\n";
        using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes(csv));

        ImportResult result = await service.ImportAsync(ImportDataset.Customers, ExportFormat.Csv, stream);

        Assert.Equal(2, result.TotalRows);
        Assert.Equal(1, result.ImportedRows);
        ImportError error = Assert.Single(result.Errors);
        Assert.Equal(3, error.RowNumber);
        Assert.Equal("Email", error.Column);
        Assert.Equal(1, await db.Customers.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_EmptyStream_ReturnsEmptyReport()
    {
        using AppDbContext db = TestDbFactory.Create();
        ImportExportService service = new(db, NullLogger<ImportExportService>.Instance);
        using MemoryStream stream = new();

        ImportResult result = await service.ImportAsync(ImportDataset.Customers, ExportFormat.Csv, stream);

        Assert.Equal(0, result.TotalRows);
        Assert.Equal(0, result.ImportedRows);
        Assert.Empty(result.Errors);
    }
}


