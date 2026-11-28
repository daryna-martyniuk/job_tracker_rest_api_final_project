using Application.Common.Interfaces.Repositories;
using Application.Skills.Exceptions;
using Domain.Skills;
using LanguageExt;
using MediatR;

namespace Application.Skills.Commands;

public record CreateSkillCommand : IRequest<Either<SkillException,Skill>>
{
 public required string Name { get; init; }
}

public class CreateSkillCommandHandler(ISkillRepository skillRepository)
 : IRequestHandler<CreateSkillCommand, Either<SkillException, Skill>>
{
    public async Task<Either<SkillException, Skill>> Handle(
        CreateSkillCommand request,
        CancellationToken cancellationToken)
    {
        var existingSkill = await skillRepository.GetByName(request.Name, cancellationToken);

        return await existingSkill.MatchAsync(
            s => new SkillAlreadyExistsException(s.Id),
            () => CreateEntity(request, cancellationToken));
    }

    private async Task<Either<SkillException, Skill>> CreateEntity(
        CreateSkillCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var skill = Skill.New(SkillId.New(), request.Name);

            return await skillRepository.Add(skill, cancellationToken);
        }
        catch (Exception exception)
        {
            return new SkillUnhendledException(SkillId.Empty(), exception);
        }
    }
}