var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
var solutionRoot = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, ".."));
builder.Services.AddSingleton<RandomDungeonFighter.DAL.Abstractions.Repositories.IRequirementsRepository>(sp =>
    new RandomDungeonFighter.DAL.Repositories.JsonFileRequirementsRepository(solutionRoot));
builder.Services.AddSingleton<RandomDungeonFighter.ServiceLayer.Abstractions.Services.IRequirementsService, RandomDungeonFighter.ServiceLayer.Services.RequirementsService>();
builder.Services.AddSingleton<RandomDungeonFighter.DAL.Abstractions.Repositories.ICharactersRepository>(sp =>
    new RandomDungeonFighter.DAL.Repositories.JsonFileCharactersRepository(solutionRoot));
builder.Services.AddSingleton<RandomDungeonFighter.ServiceLayer.Abstractions.Services.ICharactersService, RandomDungeonFighter.ServiceLayer.Services.CharactersService>();
builder.Services.AddSingleton<RandomDungeonFighter.DAL.Abstractions.Repositories.IGameSettingsRepository>(sp =>
    new RandomDungeonFighter.DAL.Repositories.JsonFileGameSettingsRepository(solutionRoot));
builder.Services.AddSingleton<RandomDungeonFighter.ServiceLayer.Abstractions.Services.IGameSettingsService, RandomDungeonFighter.ServiceLayer.Services.GameSettingsService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseAuthorization();

app.MapControllers();

app.Run();
