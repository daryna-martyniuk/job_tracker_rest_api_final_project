using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.Skills.Commands;
using Domain.Skills;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("skills")]
[ApiController]
public class SkillsController(ISender sender, ISkillQueries skillQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SkillDto>>> GetSkills(CancellationToken cancellationToken)
    {
        var skills = await skillQueries.GetAll(cancellationToken);
        return skills.Select(SkillDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SkillDto>> GetSkill(Guid id, CancellationToken cancellationToken)
    {
        var skill = await skillQueries.GetById(new SkillId(id), cancellationToken);

        return skill.Match<ActionResult<SkillDto>>(
            s => SkillDto.FromDomainModel(s),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<SkillDto>> CreateSkill(
        [FromBody] CreateSkillDto request, CancellationToken cancellationToken)
    {
        var input = new CreateSkillCommand
        {
            Name = request.Name,
        };
        var result = await sender.Send(input, cancellationToken);
        return result.Match<ActionResult<SkillDto>>(
            s => CreatedAtAction(nameof(GetSkill), new { id = s.Id.Value }, SkillDto.FromDomainModel(s)),
            e => e.ToObjectResult());
    }
}