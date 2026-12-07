using Domain.Applications;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ApplicationStatusHistoriesConfiguration : IEntityTypeConfiguration<ApplicationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusHistory> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new ApplicationStatusHistoryId(x))
            .ValueGeneratedNever();

        builder.Property(x => x.JobApplicationId)
            .HasConversion(x => x.Value, x => new JobApplicationId(x))
            .IsRequired();
        
        builder.Property(x => x.Status)
            .HasColumnType("varchar(32)")
            .HasConversion(x => x.ToString(), x => ApplicationStatus.From(x))
            .IsRequired();

        builder.Property(x => x.ChangedAt)
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.Comment)
            .HasColumnType("varchar(500)");
        
        builder.HasOne<JobApplication>()
            .WithMany(x => x.StatusHistory)
            .HasForeignKey(x => x.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.JobApplicationId);
    }
}