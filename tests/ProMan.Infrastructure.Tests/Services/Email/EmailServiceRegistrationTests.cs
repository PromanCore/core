using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Application.Common.Interfaces;
using ProMan.Infrastructure;
using ProMan.Infrastructure.Services.Email;

namespace ProMan.Infrastructure.Tests.Services.Email;

public class EmailServiceRegistrationTests
{
    [Fact]
    public void AddInfrastructure_GivenSmtpProvider_ShouldResolveSmtpEmailService()
    {
        using var serviceProvider = CreateServiceProvider("SMTP");
        using var scope = serviceProvider.CreateScope();

        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        emailService.Should().BeOfType<SmtpEmailService>();
    }

    [Fact]
    public void AddInfrastructure_GivenDevelopmentProvider_ShouldResolveDevelopmentEmailService()
    {
        using var serviceProvider = CreateServiceProvider("Development");
        using var scope = serviceProvider.CreateScope();

        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        emailService.Should().BeOfType<DevelopmentEmailService>();
    }

    private static ServiceProvider CreateServiceProvider(string provider)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=ProMan;User Id=sa;Password=Pass123!;TrustServerCertificate=true;",
                ["AISettings:Provider"] = "OpenAI",
                ["AISettings:ApiKey"] = "test-api-key",
                ["AISettings:Model"] = "gpt-4o-mini",
                ["EmailSettings:Provider"] = provider,
                ["EmailSettings:FromAddress"] = "noreply@proman.test",
                ["EmailSettings:PasswordResetBaseUrl"] = "http://localhost:5173/reset-password"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

        return services.BuildServiceProvider();
    }
}
