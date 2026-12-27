using DashStack.Blazor.Components;
using DashStack.Blazor.Features.Auth.Services;
using DashStack.Blazor.Features.Calendar.Services;
using DashStack.Blazor.Features.Contact.Services;
using DashStack.Blazor.Features.Dashboard.Services;
using DashStack.Blazor.Features.Favorites.Services;
using DashStack.Blazor.Features.Inbox.Services;
using DashStack.Blazor.Features.Invoice.Services;
using DashStack.Blazor.Features.OrderLists.Services;
using DashStack.Blazor.Features.Pricing.Services;
using DashStack.Blazor.Features.Products.Services;
using DashStack.Blazor.Features.ProductStock.Services;
using DashStack.Blazor.Features.Settings.Services;
using DashStack.Blazor.Features.Table.Services;
using DashStack.Blazor.Features.Team.Services;
using DashStack.Blazor.Features.ToDo.Services;
using DashStack.Blazor.Features.UIElements.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBootstrapBlazor();

// Feature services (replace mock services with HTTP client implementations when backend is ready).
builder.Services.AddScoped<IAuthService, MockAuthService>();
builder.Services.AddScoped<ICalendarService, MockCalendarService>();
builder.Services.AddScoped<IContactService, MockContactService>();
builder.Services.AddScoped<IDashboardService, MockDashboardService>();
builder.Services.AddScoped<IFavoritesService, MockFavoritesService>();
builder.Services.AddScoped<IInboxService, MockInboxService>();
builder.Services.AddScoped<IInvoiceService, MockInvoiceService>();
builder.Services.AddScoped<IOrdersService, MockOrdersService>();
builder.Services.AddScoped<IPricingService, MockPricingService>();
builder.Services.AddScoped<IProductsService, MockProductsService>();
builder.Services.AddScoped<ISettingsService, MockSettingsService>();
builder.Services.AddScoped<IStockService, MockStockService>();
builder.Services.AddScoped<ITableShowcaseService, MockTableShowcaseService>();
builder.Services.AddScoped<ITeamService, MockTeamService>();
builder.Services.AddScoped<ITodoService, MockTodoService>();
builder.Services.AddScoped<IUiElementsService, MockUiElementsService>();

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
