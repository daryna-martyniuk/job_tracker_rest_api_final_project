using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Applications;
using Domain.Skills;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class JobApplicationRepository(ApplicationDbContext context)
    : IJobApplicationRepository, IJobApplicationQueries
{
    public async Task<IReadOnlyList<JobApplication>> GetAll(CancellationToken cancellationToken)
    {
        return await context.JobApplications
            .AsNoTracking()
            .Include(x => x.Company)
            .Include(x => x.ApplicationSkills)
            .ThenInclude(x => x.Skill)
            .OrderByDescending(x => x.AppliedAt)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }
    
    // для редагування (AsNoTracking?)
    async Task<Option<JobApplication>> IJobApplicationQueries.GetById(JobApplicationId id, CancellationToken cancellationToken)
    {
        var entity = await context.JobApplications
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Company)
            .Include(x => x.ApplicationSkills)
            .ThenInclude(x => x.Skill)
            .Include(x => x.Documents)
            .Include(x => x.StatusHistory)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        
        return entity ?? Option<JobApplication>.None;
    }
    
    // для читання
    public async Task<Option<JobApplication>> GetById(JobApplicationId id, CancellationToken cancellationToken)
    {
        var entity = await context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        
        return entity ?? Option<JobApplication>.None;
    }
    
    public async Task<Option<JobApplication>> GetByTitle(string title, CancellationToken cancellationToken)
    {
        var entity = await context.JobApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Title == title, cancellationToken);

        return entity ?? Option<JobApplication>.None;
    }

    public async Task<JobApplication> Add(JobApplication jobApplication,
        IReadOnlyCollection<SkillId> skillIds,
        ApplicationStatusHistory firstStatus,
        CancellationToken cancellationToken)
    {
        await context.JobApplications.AddAsync(jobApplication, cancellationToken);

       await context.ApplicationSkills.AddRangeAsync(
           skillIds.Select(skillId => ApplicationSkill.New(jobApplication.Id, skillId)),
           cancellationToken);
       
       await context.ApplicationStatusHistories.AddAsync(firstStatus, cancellationToken);

       await context.SaveChangesAsync(cancellationToken);

       return jobApplication;
    }
}