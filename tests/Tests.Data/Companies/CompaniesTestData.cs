using Domain.Companies;

namespace Tests.Data.Companies;

public static class CompaniesTestData
{
    public static Company FirstTestCompany()
        => Company.New(CompanyId.New(), "Acme", "https://acme.example.com", "First test company");

    public static Company SecondTestCompany()
        => Company.New(CompanyId.New(), "Globex", null, null);
    
    public static Company ThirdTestCompany()
        => Company.New(CompanyId.New(), "Initech", null, null);
}