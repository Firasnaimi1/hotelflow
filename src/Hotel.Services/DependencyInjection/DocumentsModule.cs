using Hotel.Core.Abstractions;
using Hotel.Services.Documents;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Services.DependencyInjection;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services)
    {
        services.AddScoped<IQrCodeService, QrCodeService>();
        services.AddScoped<IPdfService, PdfService>();
        return services;
    }
}
