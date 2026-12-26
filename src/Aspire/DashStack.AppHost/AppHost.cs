var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("dashstack-blazor", "../../Apps/DashStack.Blazor/DashStack.Blazor.csproj");

await builder.Build().RunAsync().ConfigureAwait(false);
