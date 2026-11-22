using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hotel.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        string adminDirectory = FindAdminDirectory();
        string environmentConnection = Environment.GetEnvironmentVariable("HOTELFLOW_CONNECTION") ?? string.Empty;
        string localPath = Path.Combine(adminDirectory, "appsettings.Local.json");
        string basePath = Path.Combine(adminDirectory, "appsettings.json");
        string connectionString = !string.IsNullOrWhiteSpace(environmentConnection)
            ? environmentConnection
            : ReadConnection(localPath) ?? ReadConnection(basePath)
                ?? "Server=localhost;Port=3306;Database=hotelflow;User=root;Password=CHANGE_ME;";

        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;

        return new AppDbContext(options);
    }

    private static string? ReadConnection(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty("Default")
            .GetString();
    }

    private static string FindAdminDirectory()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string relativeCandidate = Path.GetFullPath(Path.Combine(directory.FullName, "..", "Hotel.Admin"));
            if (Directory.Exists(relativeCandidate))
            {
                return relativeCandidate;
            }
            string solutionCandidate = Path.GetFullPath(Path.Combine(directory.FullName, "src", "Hotel.Admin"));
            if (Directory.Exists(solutionCandidate))
            {
                return solutionCandidate;
            }
            directory = directory.Parent;
        }
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Hotel.Admin"));
    }
}
