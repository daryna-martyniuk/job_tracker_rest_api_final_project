using Domain.Skills;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface ISkillQueries
{
    Task<IReadOnlyList<Skill>> GetAll(CancellationToken cancellationToken);
    Task<Option<Skill>> GetById(SkillId id, CancellationToken cancellationToken);
}