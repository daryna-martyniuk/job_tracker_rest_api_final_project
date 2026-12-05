using Domain.Skills;

namespace Tests.Data.Skills;

public static class SkillsTestData
{
    public static Skill FirstTestSkill() => Skill.New(SkillId.New(), "Python");
    public static Skill SecondTestSkill() => Skill.New(SkillId.New(), "React");
    public static Skill ThirdTestSkill() => Skill.New(SkillId.New(), "SQL");
}