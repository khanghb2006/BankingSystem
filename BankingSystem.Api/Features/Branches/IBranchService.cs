using BankingSystem.Api.Domain;
using BankingSystem.Api.Features.Branches.Dtos;
namespace BankingSystem.Api.Features.Branches;

/*
    Contract of the Branches feature. Other features
        depend on this interface 
*/
public interface IBranchService
{
    Task<List<Branch>> SearchAsync
        (string? name , string? status, CancellationToken cancellation);

    Task<Branch> GetByIdAsync
        (string branchId, CancellationToken cancellation);

    
    Task<Branch> CreateAsync (
        CreateBranchRequestDto request,
        CancellationToken cancellationToken
    );
}

