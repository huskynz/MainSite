namespace HuskyNZ.V13.Models;

/// <param name="TurnstileSiteKey">Null when Turnstile is not configured, so the form cannot be sent.</param>
/// <param name="Notice">A problem with the whole form, not with one field.</param>
public record ContactPage(ContactForm Form, string? TurnstileSiteKey, IReadOnlyDictionary<string, string> Errors, string? Notice)
{
    public static ContactPage Empty(string? turnstileSiteKey) =>
        new(new ContactForm(), turnstileSiteKey, new Dictionary<string, string>(), null);
}
