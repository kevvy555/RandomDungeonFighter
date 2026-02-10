using MudBlazor.Services;

using RandomDungeonFighter.Components;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Application.Requirements;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();

builder.Services.AddSingleton<IRequirementsStore, JsonFileRequirementsStore>();
builder.Services.AddSingleton<RequirementsService>();

builder.Services.AddSingleton<ICharacterStore, JsonFileCharacterStore>();
builder.Services.AddSingleton<CharacterService>();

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
