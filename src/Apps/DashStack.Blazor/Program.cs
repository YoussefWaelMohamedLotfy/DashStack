using DashStack.Blazor.Components;
using DashStack.Blazor.Features.Dashboard.Services;
using DashStack.Blazor.Features.Inbox.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBootstrapBlazor();

// Feature services (replace MockDashboardService / MockInboxService with HTTP client implementations when backend is ready).
builder.Services.AddScoped<IDashboardService, MockDashboardService>();
builder.Services.AddScoped<IInboxService, MockInboxService>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync().ConfigureAwait(false);
