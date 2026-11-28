using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Skills;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class SkillRepository(ApplicationDbContext context) : ISkillRepository, ISkillQueries
{
    public async Task<IReadOnlyList<Skill>> GetAll(CancellationToken cancellationToken)
    {
        return await context.Skills
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Skill>> GetById(SkillId id, CancellationToken cancellationToken)
    {
        var entity = await context.Skills
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Skill>.None;
    } 
    public async Task<Option<Skill>> GetByName(string name, CancellationToken cancellationToken)
     {
         var entity = await context.Skills
             .AsNoTracking()
             .FirstOrDefaultAsync(x => x.Name == name, cancellationToken);
 
         return entity ?? Option<Skill>.None;
     }

    public async Task<IReadOnlyList<SkillId>> FindMissingIds(IReadOnlyCollection<SkillId> ids, CancellationToken cancellationToken)
    {
        var existingIds = await context.Skills
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        return ids.Except(existingIds).ToList();
    }
    public async Task<Skill> Add(Skill skill, CancellationToken cancellationToken)
         {
             await context.Skills.AddAsync(skill, cancellationToken);
             await context.SaveChangesAsync(cancellationToken);
     
             return skill;
         }
}