using Domain.Skills;

namespace Application.Skills.Exceptions;

public abstract class SkillException(SkillId skillId, string message, Exception? innerException = null) 
    : Exception(message, innerException)
{
    public SkillId SkillId { get; } = skillId;
}

public class SkillAlreadyExistsException(SkillId skillId)
    : SkillException(skillId, $"Skill already exists under id {skillId}");
    
public class SkillNotFoundException(SkillId skillId)
    : SkillException(skillId, $"Skill not found under id {skillId}");

public class SkillUnhendledException(SkillId skillId, Exception? innerException = null)
    : SkillException(skillId,  $"Unhandled exception under id {skillId}", innerException);