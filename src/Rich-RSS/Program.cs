using Rich_RSS.Endpoints;

namespace Rich_RSS;

public class Program
{
    public static void Main(string[] args)
    {
        // Add dependencies to SetupServices.cs
        var app = WebApplication.CreateBuilder(args).ConfigureServices();

        app.ConfigurePipeline();

        // Minimal API endpoints for feed management and article retrieval.
        app.MapFeedEndpoints();

        app.Run();
    }
}