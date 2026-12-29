using PowerLog.Core.DTOs.Common;
using PowerLog.Core.DTOs.PersonalRecord;

namespace PowerLog.Core.Contracts.IServices
{
    public interface IPersonalRecordService
    {
        Task<PagedResultDto<PersonalRecordDto>> GetAllPersonalRecordsAsync(Guid userId, Guid? exerciseId,
            PaginationParamsDto paginationParamsDto, CancellationToken cancellationToken = default);
        Task<PersonalRecordDto> GetPersonalRecordByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
        Task<PersonalRecordDto> CreatePersonalRecordAsync(CreatePersonalRecordDto dto, Guid userId, CancellationToken cancellationToken = default);
        Task<PersonalRecordDto> UpdatePersonalRecordAsync(UpdatePersonalRecordDto dto, Guid id, Guid userId, CancellationToken cancellationToken = default);
        Task<bool> DeletePersonalRecordAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    }
}
