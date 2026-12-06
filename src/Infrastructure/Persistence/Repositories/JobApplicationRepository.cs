using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Applications;
using Domain.Companies;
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
    
    public async Task<IReadOnlyList<JobApplication>> Filter(
    string? title,
    string? description,
    CompanyId? companyId,
    SkillId? skillId,
    ApplicationStatus? status,
    WorkFormat? workFormat,
    EmploymentType? employmentType,
    DateOnly? appliedAtFrom,
    DateOnly? appliedAtTo,
    DateTime? createdAtFrom,
    DateTime? createdAtTo,
    CancellationToken cancellationToken)
    {
        IQueryable<JobApplication> query = context.JobApplications
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Company)
            .Include(x => x.ApplicationSkills).ThenInclude(x => x.Skill)
            .Include(x => x.Documents)
            .Include(x => x.StatusHistory);

        if (!string.IsNullOrWhiteSpace(title))
        {
            query = query.Where(x => EF.Functions.ILike(x.Title, LikePattern.Contains(title)));
        }

        if (!string.IsNullOrWhiteSpace(description))
        {
            query = query.Where(x => x.Description != null
                                     && EF.Functions.ILike(x.Description, LikePattern.Contains(description)));
        }

        if (companyId is not null)
        {
            query = query.Where(x => x.CompanyId == companyId);
        }

        if (skillId is not null)
        {
            query = query.Where(x => x.ApplicationSkills!.Any(link => link.SkillId == skillId));
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (workFormat is not null)
        {
            query = query.Where(x => x.WorkFormat == workFormat.Value);
        }

        if (employmentType is not null)
        {
            query = query.Where(x => x.EmploymentType == employmentType.Value);
        }

        if (appliedAtFrom is not null)
        {
            query = query.Where(x => x.AppliedAt >= appliedAtFrom.Value);
        }

        if (appliedAtTo is not null)
        {
            query = query.Where(x => x.AppliedAt <= appliedAtTo.Value);
        }

        if (createdAtFrom is not null)
        {
            query = query.Where(x => x.CreatedAt >= createdAtFrom.Value);
        }

        if (createdAtTo is not null)
        {
            query = query.Where(x => x.CreatedAt <= createdAtTo.Value);
        }

        return await query
            .OrderByDescending(x => x.AppliedAt)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}