using Microsoft.AspNetCore.Mvc;
using RandomDungeonFighter.DAL.Models.Settings;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private readonly IGameSettingsService _service;

    public SettingsController(IGameSettingsService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<GameSettings> Get(CancellationToken cancellationToken)
        => _service.GetAsync(cancellationToken);

    [HttpPut]
    public Task Put([FromBody] GameSettings settings, CancellationToken cancellationToken)
        => _service.SaveAsync(settings, cancellationToken);
}
