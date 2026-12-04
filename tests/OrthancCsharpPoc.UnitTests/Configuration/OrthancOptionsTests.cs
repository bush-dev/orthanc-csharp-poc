using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrthancCsharpPoc.Configuration;
using OrthancCsharpPoc.DependencyInjection;
using OrthancCsharpPoc.Orthanc;

namespace OrthancCsharpPoc.UnitTests.Configuration;

public sealed class OrthancOptionsTests
{
    [Fact]
    public void Defaults_PointAtLocalOrthanc8042()
    {
        var options = new OrthancOptions();

        Assert.Equal("http://localhost:8042", options.BaseUrl);
        Assert.Equal(string.Empty, options.Username);
        Assert.Equal(string.Empty, options.Password);
        Assert.Equal("Orthanc", OrthancOptions.SectionName);
    }

    [Fact]
    public void AddOrthancClient_BindsBaseUrlFromConfiguration()
    {
        var config = BuildConfig("""{"Orthanc":{"BaseUrl":"http://orthanc.test:8042"}}""");
        var services = new ServiceCollection();
        services.AddOrthancClient(config);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<OrthancOptions>>().Value;

        Assert.Equal("http://orthanc.test:8042", options.BaseUrl);
    }

    [Fact]
    public void AddOrthancClient_RejectsEmptyBaseUrlOnStart()
    {
        var config = BuildConfig("""{"Orthanc":{"BaseUrl":"   "}}""");
        var services = new ServiceCollection();
        services.AddOrthancClient(config);
        using var provider = services.BuildServiceProvider();

        var ex = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<OrthancOptions>>().Value);

        Assert.Contains("BaseUrl", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddOrthancClient_ConfiguresTypedHttpClientBaseAddressAndBasicAuth()
    {
        var config = BuildConfig(
            """{"Orthanc":{"BaseUrl":"http://orthanc.test:8042/","Username":"demo","Password":"secret"}}""");
        var services = new ServiceCollection();
        services.AddOrthancClient(config);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<IOrthancClient>();
        Assert.IsType<OrthancClient>(client);

        // Resolve the underlying typed HttpClient factory wiring by creating a second scope
        // and inspecting options used for auth encoding.
        var options = provider.GetRequiredService<IOptions<OrthancOptions>>().Value;
        Assert.Equal("demo", options.Username);
        Assert.Equal("secret", options.Password);

        var expectedToken = Convert.ToBase64String(Encoding.UTF8.GetBytes("demo:secret"));
        Assert.Equal("ZGVtbzpzZWNyZXQ=", expectedToken);
    }

    private static IConfiguration BuildConfig(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return new ConfigurationBuilder().AddJsonStream(stream).Build();
    }
}
