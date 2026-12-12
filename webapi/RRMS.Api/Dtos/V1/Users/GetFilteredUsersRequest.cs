using RRMS.Api.Dtos.Common;
using RRMS.Application.Models.Users;
using RRMS.Domain.Exceptions;

namespace RRMS.Api.Dtos.V1.Users;

public class GetFilteredUsersRequest : FilterRequest<GetFilteredUserResponseItem>
{
    public override FilterQueryMapRequest<GetFilteredUserResponseItem> GetFilterRequestMap() =>
        new FilterQueryMapRequest<GetFilteredUserResponseItem>()
            .Map("userName", x => x.UserName)
            .Map("email", x => x.Email)
            .Map("firstName", x => x.FirstName)
            .Map("lastName", x => x.LastName)
            .Map("status", x => x.Status)
            .Map("role.displayName", x => x.Roles.Select(role => role.DisplayName))
            .Map("sex", x => x.Sex)
            .Map("birthDate", x => x.BirthDate);

    public static GetFilteredUsersRequestModel ToModel(GetFilteredUsersRequest request)
    {
        if (request.SortFields.Any(field => string.Equals(field.FieldName?.Trim(), "role.displayName", StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnprocessableEntityException("Sorting by role display name is not supported.");
        }

        return new GetFilteredUsersRequestModel
        {
            CurrentPage = request.CurrentPage,
            ItemsPerPage = request.ItemsPerPage,
            SearchGlobalText = request.SearchGlobalText,
            FilterGroup = request.BuildFilterGroup(),
            FilterCriteria = request.BuildFilterCriteria(),
            SortFields = request.BuildSortFields(),
            TimeZoneId = request.ParseTimeZone()
        };
    }
}
