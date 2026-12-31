using HuskyNZ.V13.Models;
using HuskyNZ.V13.Services;
using Microsoft.AspNetCore.Mvc;

namespace HuskyNZ.V13.Controllers;

public class ContactController(ContactDeliveryService delivery, TurnstileService turnstile) : Controller
{
    [Page("/contact")]
    public IActionResult Index() => View(ContactPage.Empty(turnstile.SiteKey));

    [HttpPost("/contact")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Send(
        [FromForm] ContactForm form,
        [FromForm(Name = TurnstileService.FieldName)] string? turnstileToken,
        CancellationToken cancellationToken)
    {
        form.Normalize();

        var errors = form.Validate();
        if (errors.Count > 0)
        {
            return ShowForm(form, errors, "Your message has not been sent yet. Check the fields marked below.");
        }

        var visitorAddress = Request.Headers["CF-Connecting-IP"].FirstOrDefault()
            ?? HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!await turnstile.VerifyAsync(turnstileToken, visitorAddress, cancellationToken))
        {
            return ShowForm(form, notice: "We couldn't verify that you're human, so your message was not sent. It is still here: complete the check and press Send again.");
        }

        var sent = await delivery.SendAsync(new ContactMessage(form.Name, form.Email, form.Message, DateTimeOffset.UtcNow));
        return sent
            ? RedirectToAction(nameof(Sent))
            : ShowForm(form, notice: "Your message could not be delivered. It is still here so you can copy it: please email it to peter@husky.nz.");
    }

    [Page("/contact/sent")]
    public IActionResult Sent() => View();

    private ViewResult ShowForm(ContactForm form, Dictionary<string, string>? errors = null, string? notice = null) =>
        View(nameof(Index), new ContactPage(form, turnstile.SiteKey, errors ?? [], notice));
}
