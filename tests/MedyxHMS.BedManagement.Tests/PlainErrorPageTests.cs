using MedyxHMS.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class PlainErrorPageTests
{
    [Theory]
    [InlineData("/Billing", "text/html", "<h1>")]
    [InlineData("/api/mobile/me", "application/json", "\"error\":\"unavailable\"")]
    public async Task When_nothing_works_the_answer_is_plain_and_says_nothing_technical(string path, string accept, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Headers.Accept = accept;
        context.Response.Body = new MemoryStream();
        await new PlainErrorPage(_ => throw new InvalidOperationException("Secret server name"), NullLogger<PlainErrorPage>.Instance).InvokeAsync(context);

        context.Response.Body.Position = 0;
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal(503, context.Response.StatusCode);
        Assert.Contains(expected, text);
        Assert.DoesNotContain("Secret", text);
    }
}
