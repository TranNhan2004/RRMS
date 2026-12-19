using RRMS.Application.Interfaces.Repositories.Provinces;
using RRMS.Application.Interfaces.Repositories.Wards;
using RRMS.Application.Interfaces.Services.Addresses;
using RRMS.Application.Models.Addresses;
using RRMS.Application.Models.Common;

namespace RRMS.Application.Services.Addresses;

public class AddressQueryService : IAddressQueryService
{
    private readonly IProvinceQueryRepository _provinceQueryRepository;
    private readonly IWardQueryRepository _wardQueryRepository;

    public AddressQueryService(IProvinceQueryRepository provinceQueryRepository, IWardQueryRepository wardQueryRepository)
    {
        _provinceQueryRepository = provinceQueryRepository;
        _wardQueryRepository = wardQueryRepository;
    }

    public Task<FilterResult<GetFilteredProvinceResponseItemModel>> GetFilteredProvincesAsync(
        GetFilteredProvincesRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return _provinceQueryRepository.FindFilteredProvincesAsync(request, cancellationToken);
    }

    public Task<FilterResult<GetFilteredWardResponseItemModel>> GetFilteredWardsAsync(
        GetFilteredWardsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return _wardQueryRepository.FindFilteredWardsAsync(request, cancellationToken);
    }
}
