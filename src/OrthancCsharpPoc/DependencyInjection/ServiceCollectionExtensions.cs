using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrthancCsharpPoc.Configuration;
using OrthancCsharpPoc.Orthanc;

namespace OrthancCsharpPoc.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Orthanc options and a typed <see cref="IOrthancClient"/> via <c>IHttpClientFactory</c>.
    /// </summary>
    public static IServiceCollection AddOrthancClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OrthancOptions>()
            .Bind(configuration.GetSection(OrthancOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.BaseUrl),
                "Orthanc:BaseUrl must not be empty.")
            .ValidateOnStart();

        services.AddHttpClient<IOrthancClient, OrthancClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<OrthancOptions>>().Value;
            var baseUrl = options.BaseUrl.TrimEnd('/');

            client.BaseAddress = new Uri(baseUrl + "/");
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrWhiteSpace(options.Username))
            {
                var raw = $"{options.Username}:{options.Password}";
                var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Basic", token);
            }
        });

        return services;
    }
}
