using System.Net.Mail;

namespace HuskyNZ.V13.Models;

/// <summary>What a visitor typed into the contact form, and what is wrong with it.</summary>
public class ContactForm
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 254;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>Tidies the values. Missing fields arrive as null, whatever the types say.</summary>
    public void Normalize()
    {
        Name = Name?.Trim() ?? string.Empty;
        Email = Email?.Trim() ?? string.Empty;
        Message = Message?.ReplaceLineEndings("\n").Trim() ?? string.Empty;
    }

    /// <summary>Problems to show next to each field, by field name.</summary>
    public Dictionary<string, string> Validate()
    {
        var errors = new Dictionary<string, string>();
        if (Name.Length is 0 or > MaxNameLength)
        {
            errors[nameof(Name)] = $"Enter your name, up to {MaxNameLength} characters.";
        }

        if (Email.Length is 0 or > MaxEmailLength || !IsValidEmail(Email))
        {
            errors[nameof(Email)] = "Enter an email address I can reply to, such as name@example.com.";
        }

        if (Message.Length == 0)
        {
            errors[nameof(Message)] = "Enter a message.";
        }
        else if (Message.Length > ContactFormLimits.MaxMessageLength)
        {
            errors[nameof(Message)] = $"Shorten your message to {ContactFormLimits.MaxMessageLength:N0} characters. It has {Message.Length:N0}.";
        }

        return errors;
    }

    private static bool IsValidEmail(string email) =>
        MailAddress.TryCreate(email, out var address) && address.Address == email;
}
