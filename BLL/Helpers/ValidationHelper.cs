using System.Text.RegularExpressions;
using BLL.Exceptions;

namespace BLL.Helpers;

public static partial class ValidationHelper
{
    [GeneratedRegex(@"^(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&.])[A-Za-z\d@$!%*?&.]{8,}$")]
    private static partial Regex PasswordRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    public static void ValidatePassword(string password)
    {
        if (!PasswordRegex().IsMatch(password))
            throw new ValidationException(
                "Le mot de passe doit contenir au minimum 8 caractères, une majuscule, un chiffre et un caractère spécial (@$!%*?&.).");
    }

    public static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !EmailRegex().IsMatch(email))
            throw new ValidationException("L'adresse email n'est pas valide.");
    }

    public static void ValidateUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3 || username.Length > 30)
            throw new ValidationException("Le nom d'utilisateur doit contenir entre 3 et 30 caractères.");
    }
}
