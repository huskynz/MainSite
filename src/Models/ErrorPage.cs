namespace HuskyNZ.V13.Models;

public record ErrorPage(int StatusCode, string Heading, string Text, string? RequestId)
{
    public static ErrorPage For(int statusCode, string requestId) => statusCode switch
    {
        400 => new(400, "That request could not be read",
            "If you were sending a form, the page may have been open for too long. Go back, reload it and try again.", null),
        404 => new(404, "Page not found",
            "The page you tried to venture to does not exist or may have been moved.", null),
        405 => new(405, "That address does not work that way",
            "The page exists, but not for that kind of request. Try opening it from the menu.", null),
        >= 500 => new(statusCode, "Something went wrong",
            "The site could not finish that request. Try again in a moment. If it keeps happening, email peter@husky.nz and include the reference below.", requestId),
        _ => new(statusCode, "That did not work",
            "The site could not accept that request. Try again from the menu.", null),
    };
}
