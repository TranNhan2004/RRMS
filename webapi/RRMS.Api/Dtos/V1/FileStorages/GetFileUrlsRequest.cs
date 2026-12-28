using System.ComponentModel.DataAnnotations;
using RRMS.Application.Models.FileStorages;

namespace RRMS.Api.Dtos.V1.FileStorages;

public class GetFileUrlsRequest : IValidatableObject
{
    public Guid? FileId { get; init; }
    public string? ReferenceId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if ((!FileId.HasValue || FileId == Guid.Empty) && string.IsNullOrWhiteSpace(ReferenceId))
        {
            yield return new ValidationResult("Provide a file ID or reference ID.", [nameof(FileId), nameof(ReferenceId)]);
        }
    }

    public static GetFileUrlsRequestModel ToModel(GetFileUrlsRequest request)
    {
        return new GetFileUrlsRequestModel
        {
            Files =
            [
                new()
                {
                    FileId = request.FileId,
                    ReferenceId = request.ReferenceId
                }
            ]
        };
    }
}
