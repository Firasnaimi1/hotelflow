#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace Hotel.Core.Abstractions;

public interface IAdminSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
