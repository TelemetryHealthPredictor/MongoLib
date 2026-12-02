using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoLib.Init;

namespace MongoLib
{
    public static class MongoLibServiceCollectionExtensions
    {
        public static IServiceCollection AddMongoLib(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<MongoOptions>()
                .Bind(configuration.GetSection(MongoOptions.SectionName))
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                    $"{MongoOptions.SectionName}:{nameof(MongoOptions.ConnectionString)} is required.")
                .Validate(
                    o => !string.IsNullOrWhiteSpace(o.DatabaseName),
                    $"{MongoOptions.SectionName}:{nameof(MongoOptions.DatabaseName)} is required.")
                .ValidateOnStart();

            services.AddSingleton<IMongoClient>(provider =>
                new MongoClient(provider.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));

            services.AddSingleton<MongoContext>();

            // The initializer's constructor is internal, and the default DI container only
            // uses public constructors, so it is registered with a factory.
            services.AddSingleton<MongoDbInitializer>(provider =>
                new MongoDbInitializer(provider.GetRequiredService<MongoContext>()));

            services.AddSingleton<ITelemetryWriter>(sp =>
                new TelemetryWriter(sp.GetRequiredService<MongoContext>()));

            services.AddSingleton<ITelemetryReader>(sp =>
                new TelemetryReader(sp.GetRequiredService<MongoContext>()));

            services.AddSingleton<IHealthWriter>(sp =>
                new HealthWriter(sp.GetRequiredService<MongoContext>()));

            return services;
        }
    }
}