var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton<RandomDungeonFighter.DAL.Abstractions.Repositories.IRequirementsRepository>(sp =>
    new RandomDungeonFighter.DAL.Repositories.JsonFileRequirementsRepository(builder.Environment.ContentRootPath));
builder.Services.AddSingleton<RandomDungeonFighter.ServiceLayer.Abstractions.Services.IRequirementsService, RandomDungeonFighter.ServiceLayer.Services.RequirementsService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
