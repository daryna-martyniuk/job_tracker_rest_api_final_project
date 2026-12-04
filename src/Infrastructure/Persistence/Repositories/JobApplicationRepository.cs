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
            .AsSplitQuery()
            .Include(x => x.Company)
            .Include(x => x.ApplicationSkills).ThenInclude(x => x.Skill)
            .Include(x => x.Documents)
            .Include(x => x.StatusHistory)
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

    public async Task<JobApplication> Update(JobApplication jobApplication,
        IReadOnlyCollection<SkillId> skillIds,
        CancellationToken cancellationToken)
    {
        var currentLinks = await context.ApplicationSkills
            .Where(x => x.JobApplicationId == jobApplication.Id)
            .ToListAsync(cancellationToken);

        var linksToRemove = currentLinks
            .Where(link => !skillIds.Contains(link.SkillId))
            .ToList();

        var linksToAdd = skillIds
            .Where(skillId => currentLinks.All(link => link.SkillId != skillId))
            .Select(skillId => ApplicationSkill.New(jobApplication.Id, skillId))
            .ToList();
        
        context.ApplicationSkills.RemoveRange(linksToRemove);
        await context.ApplicationSkills.AddRangeAsync(linksToAdd, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return jobApplication;
    }
    
    public async Task<JobApplication> UpdateStatus(
        JobApplication application,
        ApplicationStatusHistory history,
        CancellationToken cancellationToken)
    {
        await context.ApplicationStatusHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return application;
    }

    public async Task<ApplicationDocument> AddDocument(
        ApplicationDocument document,
        CancellationToken cancellationToken)
    {
        await context.ApplicationDocuments.AddAsync(document, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return document;
    }

    public async Task Delete(JobApplication application, CancellationToken cancellationToken)
    {
        context.JobApplications.Remove(application);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Option<ApplicationDocument>> GetDocumentByHash(
        JobApplicationId applicationId, string contentHash, CancellationToken cancellationToken)
    {
        var entity = await context.ApplicationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.JobApplicationId == applicationId && x.Hash == contentHash, cancellationToken);
        return entity ?? Option<ApplicationDocument>.None;
    }
    public async Task<Option<ApplicationDocument>> GetDocument(
        JobApplicationId applicationId,
        ApplicationDocumentId documentId,
        CancellationToken cancellationToken)
    {
        var entity = await context.ApplicationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == documentId && x.JobApplicationId == applicationId,
                cancellationToken);

        return entity ?? Option<ApplicationDocument>.None;
    }

    public async Task DeleteDocument(ApplicationDocument document, CancellationToken cancellationToken)
    {
        context.ApplicationDocuments.Remove(document);
        await context.SaveChangesAsync(cancellationToken);
    }
}