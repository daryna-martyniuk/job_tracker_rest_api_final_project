using Domain.Applications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ApplicationDocumentsConfiguration : IEntityTypeConfiguration<ApplicationDocument>
{
    public void Configure(EntityTypeBuilder<ApplicationDocument> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new ApplicationDocumentId(x))
            .ValueGeneratedNever();

        builder.Property(x => x.JobApplicationId)
            .HasConversion(x => x.Value, x => new JobApplicationId(x))
            .IsRequired();

        builder.Property(x => x.OriginalName)
            .HasColumnType("varchar(255)")
            .IsRequired();
        
        builder.Property(x => x.ContentType)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(x => x.SizeBytes).IsRequired();

        builder.Property(x => x.UploadedAt)
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();
        
        builder.HasOne<JobApplication>()
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(x => x.Hash)
            .HasColumnType("varchar(64)")
            .IsRequired();
        builder.HasIndex(x => new { x.JobApplicationId, x.Hash }).IsUnique();
    }
}