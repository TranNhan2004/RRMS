namespace RRMS.Application.Models.Users;

public class LocalBypassUserResponseModel
{
    public Guid Id { get; init; }
    public string? UserName { get; init; }
    public string Email { get; init; } = null!;
    public string ActiveRole { get; init; } = null!;
    public IReadOnlyList<string> Roles { get; init; } = [];
}
