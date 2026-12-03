using CampusResourceBooking.Api.DTOs;

namespace CampusResourceBooking.Api.Services
{
    public interface IResourceService
    {
        Task<List<ResourceDto>> SearchAsync(string? search, string? category, DateOnly? date);

        Task<List<string>> GetCategoriesAsync();

        Task<ServiceResult<ResourceDetailDto>> GetByIdAsync(int id, DateOnly? date);

        Task<ServiceResult<AvailabilityDto>> GetAvailabilityAsync(int id, DateOnly date);

        Task<ResourceDto> CreateAsync(ResourceRequest request);

        Task<ServiceResult<ResourceDto>> UpdateAsync(int id, ResourceRequest request);

        Task<ServiceResult> DeleteAsync(int id);
    }
}
