using Microsoft.AspNetCore.Mvc;
using RandomDungeonFighter.DAL.Models.Requirements;
using RandomDungeonFighter.ServiceLayer.Abstractions.Services;

namespace RandomDungeonFighter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RequirementsController : ControllerBase
{
    private readonly IRequirementsService _service;

    public RequirementsController(IRequirementsService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<RequirementsDocument> Get(CancellationToken cancellationToken)
        => _service.GetAsync(cancellationToken);
}
