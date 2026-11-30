using Domain.Skills;

namespace Domain.Applications;

public class ApplicationSkill
{
    public JobApplicationId JobApplicationId { get; }
    public SkillId SkillId { get; }

    public JobApplication? JobApplication { get; } = null;
    public Skill? Skill { get; } = null;

    private ApplicationSkill(JobApplicationId jobApplicationId, SkillId skillId)
    {
        JobApplicationId = jobApplicationId;
        SkillId = skillId;
    }

    public static ApplicationSkill New(JobApplicationId jobApplicationId, SkillId skillId)
        => new(jobApplicationId, skillId);
}