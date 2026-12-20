using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Identity;

// Purpose: Which passwords may be used. The passwords of the set-up scripts and test accounts are printed in the public
// source code, so anybody can look them up: nobody may keep one, and nobody may choose one again.
namespace MedyxHMS.Services.Security
{
    public static class PasswordRules
    {
        /// <summary>New passwords. Passwords chosen before this rule keep working until they are changed.</summary>
        public const int MinimumLength = 12;

        /// <summary>SHA-256 of the passwords printed in the scripts and documents of this project.</summary>
        private static readonly HashSet<string> Published = new(StringComparer.Ordinal)
        {
            "E153C12E1D4475316DD2B8A977235EA80599836221AF4255FB23E281A8455605",
            "0A7EE05EA4CAE181183EC93A95D8DAA1035A043DB382EFD18AC6ABA8D4E95D4D",
            "65F22AC2FDDDB6C8F894E8E694A99A6780AD66F273AA18973EEC607227428B8B",
            "9FF4E88D91A609451DF91F934BB1B7D8538BB7607C160D72F4EA189FA8294EE6",
            "A6B89CE69C31AE9382A4037DEC303F9C0342AB72A55983BE70705AE77C89BCEA",
            "D3535B78E24867F3C850FEC1C8591B7A469B8F8683BE64D835057CB9FD204AA1"
        };

        private static readonly string[] CommonParts =
        {
            "password", "passw0rd", "qwerty", "123456", "abcdef", "letmein", "welcome", "hospital", "medyx", "admin", "iloveyou", "111111", "000000"
        };

        public static bool IsPublished(string? password) =>
            !string.IsNullOrEmpty(password) && Published.Contains(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))));

        /// <summary>Why a password is too easy to guess, or null when it is fine.</summary>
        public static string? Weakness(string password, params string?[] ownNames)
        {
            if (IsPublished(password)) return "This password is printed in the program's documents. Choose another one.";
            var lower = password.ToLowerInvariant();
            foreach (var name in ownNames)
            {
                var part = name?.Split('@')[0].Trim().ToLowerInvariant();
                if (part is { Length: >= 4 } && lower.Contains(part)) return "The password must not contain your name, user name or e-mail address.";
            }
            // A common word is fine inside a longer sentence, but not as most of the password.
            if (CommonParts.Any(c => lower.Contains(c) && lower.Length - c.Length < 8)) return "This password is too easy to guess. Use several unrelated words, or a password manager.";
            if (password.Distinct().Count() < 5) return "This password is too easy to guess. Use more different characters.";
            return null;
        }
    }

    /// <summary>Applies the rules when a person sets a password. Accounts made at start-up by the set-up are not affected.</summary>
    public sealed class StrongPasswordValidator : IPasswordValidator<ApplicationUser>
    {
        private readonly IHttpContextAccessor _http;
        private readonly bool _publishedAllowed;

        public StrongPasswordValidator(IHttpContextAccessor http, IConfiguration configuration)
        {
            _http = http;
            _publishedAllowed = configuration.GetValue<bool>("Security:AllowPublishedPasswords");
        }

        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
        {
            if (_http.HttpContext == null || string.IsNullOrEmpty(password) || (_publishedAllowed && PasswordRules.IsPublished(password)))
                return Task.FromResult(IdentityResult.Success);
            var weakness = PasswordRules.Weakness(password, user.UserName, user.Email, user.LastName);
            return Task.FromResult(weakness == null ? IdentityResult.Success
                : IdentityResult.Failed(new IdentityError { Code = "PasswordTooEasy", Description = weakness }));
        }
    }
}
