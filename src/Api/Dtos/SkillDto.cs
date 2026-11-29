using Domain.Skills;

namespace Api.Dtos;

public record SkillDto(Guid Id, string Name, DateTime CreatedAt)
{
    public static SkillDto FromDomainModel(Skill skill)
    {
        return new(skill.Id.Value, skill.Name, skill.CreatedAt);
    }
}
public record CreateSkillDto(string Name);