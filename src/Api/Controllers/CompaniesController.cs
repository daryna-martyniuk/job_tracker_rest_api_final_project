using Api.Common.Extensions;
using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.Companies.Commands;
using Domain.Companies;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("companies")]
[ApiController]
public class CompaniesController(ISender sender, ICompanyQueries companyQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CompanyDto>>> GetCompanies(CancellationToken cancellationToken)
    {
        var companies = await companyQueries.GetAll(cancellationToken);
        return companies.Select(CompanyDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CompanyDto>> GetCompany(Guid id, CancellationToken cancellationToken)
    {
        var company = await companyQueries.GetById(new CompanyId(id), cancellationToken);

        return company.Match<ActionResult<CompanyDto>>(
            c => CompanyDto.FromDomainModel(c),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<CompanyDto>> CreateCompany(
        [FromBody] CreateCompanyDto request, CancellationToken cancellationToken)
    {
        var input = new CreateCompanyCommand
        {
            Name = request.Name,
            Website = request.Website.NullIfWhiteSpace(),
            Notes = request.Notes.NullIfWhiteSpace()
        };
        var result = await sender.Send(input, cancellationToken);
        
        return result.Match<ActionResult<CompanyDto>>(
            c => CreatedAtAction(nameof(GetCompany), new { id = c.Id.Value }, CompanyDto.FromDomainModel(c)),
            e => e.ToObjectResult());
    }
    
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CompanyDto>> UpdateCompany(
        Guid id,
        [FromBody] UpdateCompanyDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateCompanyCommand
        {
            CompanyId = id,
            Name = request.Name,
            Website = request.Website.NullIfWhiteSpace(),
            Notes = request.Notes.NullIfWhiteSpace()
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<CompanyDto>>(
            c => CompanyDto.FromDomainModel(c),
            e => e.ToObjectResult());
    }
}