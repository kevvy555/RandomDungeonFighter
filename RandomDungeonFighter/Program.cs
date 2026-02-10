using MudBlazor.Services;

using RandomDungeonFighter.Components;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Application.Requirements;
using RandomDungeonFighter.Application.Settings;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl))
    throw new InvalidOperationException("Missing configuration value: Api:BaseUrl");

builder.Services.AddHttpClient<IRequirementsStore, ApiRequirementsStore>(http =>
{
    http.BaseAddress = new Uri(apiBaseUrl, UriKind.Absolute);
});
builder.Services.AddSingleton<RequirementsService>();

builder.Services.AddHttpClient<ICharacterStore, ApiCharacterStore>(http =>
{
    http.BaseAddress = new Uri(apiBaseUrl, UriKind.Absolute);
});
builder.Services.AddSingleton<CharacterService>();

builder.Services.AddHttpClient<ApiGameSettingsClient>(http =>
{
    http.BaseAddress = new Uri(apiBaseUrl, UriKind.Absolute);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
