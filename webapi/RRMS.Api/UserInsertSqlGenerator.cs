using System.Net.Mail;
using System.Text;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Domain.Constants.Uam;

namespace RRMS.Api;

public sealed class UserInsertSqlGenerator
{
    private readonly IPasswordService _passwordService;

    public UserInsertSqlGenerator(IPasswordService passwordService)
    {
        _passwordService = passwordService;
    }

    public string Generate(string userName, string email, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        userName = userName.Trim();
        email = email.Trim().ToLowerInvariant();
        if (userName.Length > 64 || email.Length > 255 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
        {
            throw new ArgumentException("Provide a username of at most 64 characters and a valid email of at most 255 characters.");
        }

        var userId = Guid.CreateVersion7();
        var credentialId = Guid.CreateVersion7();
        var userRoleId = Guid.CreateVersion7();
        var passwordHash = _passwordService.Hash(password);

        return $"""
            BEGIN;
            INSERT INTO users (id, user_name, email, status, is_email_verified, created_at)
            VALUES ('{userId}', {ToSqlText(userName)}, {ToSqlText(email)}, 'Active', TRUE, CURRENT_TIMESTAMP(6));
            INSERT INTO user_credentials (id, user_id, password_hash, created_at)
            VALUES ('{credentialId}', '{userId}', {ToSqlText(passwordHash)}, CURRENT_TIMESTAMP(6));
            INSERT INTO user_roles (id, user_id, role_id, created_at)
            VALUES ('{userRoleId}', '{userId}', (SELECT id FROM roles WHERE code = '{RoleCodes.Admin}'), CURRENT_TIMESTAMP(6));
            COMMIT;
            """;
    }

    private static string ToSqlText(string value) =>
        $"convert_from(decode('{Convert.ToHexString(Encoding.UTF8.GetBytes(value))}', 'hex'), 'UTF8')";
}
