using Microsoft.AspNetCore.Mvc;
using RandomDungeonFighter.DAL.Models.Requirements;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RequirementsController : ControllerBase
{
    private readonly IRequirementsService _service;

    private readonly RandomDungeonFighter.DAL.Abstractions.Repositories.IRequirementsRepository _repo;

    public RequirementsController(IRequirementsService service, RandomDungeonFighter.DAL.Abstractions.Repositories.IRequirementsRepository repo)
    {
        _service = service;
        _repo = repo;
    }

    [HttpGet]
    public Task<RequirementsDocument> Get(CancellationToken cancellationToken)
        => _service.GetAsync(cancellationToken);

    [HttpPut]
    public Task Put([FromBody] RequirementsDocument doc, CancellationToken cancellationToken)
        => _repo.SaveAsync(doc, cancellationToken);
}
