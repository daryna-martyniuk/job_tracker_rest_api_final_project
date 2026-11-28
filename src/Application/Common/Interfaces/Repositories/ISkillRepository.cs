using Domain.Skills;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface ISkillRepository
{
    Task<Option<Skill>>  GetById(SkillId id, CancellationToken cancellationToken);
    Task<Option<Skill>> GetByName(string skillName, CancellationToken cancellationToken);
    Task<IReadOnlyList<SkillId>> FindMissingIds(IReadOnlyCollection<SkillId> ids, CancellationToken cancellationToken);// для перевірки того, що всі скіли для заявки існують
    Task<Skill> Add(Skill skill, CancellationToken cancellationToken);
}