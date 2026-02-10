using Microsoft.AspNetCore.Mvc;
using RandomDungeonFighter.DAL.Models.Characters;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CharactersController : ControllerBase
{
    private readonly ICharactersService _service;

    public CharactersController(ICharactersService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<CharactersDocument> Get(CancellationToken cancellationToken)
        => _service.GetAsync(cancellationToken);

    [HttpPut]
    public Task Put([FromBody] CharactersDocument doc, CancellationToken cancellationToken)
        => _service.SaveAsync(doc, cancellationToken);
}
