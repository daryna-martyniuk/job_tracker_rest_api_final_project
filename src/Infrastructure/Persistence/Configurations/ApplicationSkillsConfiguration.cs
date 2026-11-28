using Domain.Applications;
using Domain.Skills;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ApplicationSkillsConfiguration : IEntityTypeConfiguration<ApplicationSkill>
{
    public void Configure(EntityTypeBuilder<ApplicationSkill> builder)
    {
        builder.HasKey(x => new {x.JobApplicationId, x.SkillId});
        builder.Property(x => x.JobApplicationId)
            .HasConversion(x => x.Value, x => new JobApplicationId(x));
        builder.Property(x => x.SkillId)
            .HasConversion(x => x.Value, x => new SkillId(x));
        
        builder.HasOne(x => x.JobApplication)
            .WithMany(x => x.ApplicationSkills)
            .HasForeignKey(x => x.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasOne(x => x.Skill)
            .WithMany(x => x.ApplicationSkills)
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
            
    }
}