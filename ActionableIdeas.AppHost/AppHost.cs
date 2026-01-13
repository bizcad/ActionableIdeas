var builder = DistributedApplication.CreateBuilder(args);

// The ApiService reads its connection string from appsettings.json
// No need to add it here as a Aspire resource reference

var apiService = builder.AddProject<Projects.ActionableIdeas_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

// Web frontend
builder.AddProject<Projects.ActionableIdeas_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
