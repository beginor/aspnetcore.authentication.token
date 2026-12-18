using System;
using System.Threading.Tasks;
using Beginor.AspNetCore.Authentication.Token;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using NUnit.Framework;

namespace UnitTest;

public class TokenHandlerTests {

    private static async Task<AuthenticateResult> AuthenticateAsync(
        Action<HttpContext> configureRequest,
        Action<TokenOptions>? configureOptions = null
    ) {
        var options = new TokenOptions();
        configureOptions?.Invoke(options);
        var monitor = new TestOptionsMonitor(options);
        var handler = new TokenHandler(monitor, NullLoggerFactory.Instance, System.Text.Encodings.Web.UrlEncoder.Default);
        var context = new DefaultHttpContext();
        configureRequest(context);
        var scheme = new AuthenticationScheme(TokenOptions.DefaultSchemaName, TokenOptions.DefaultSchemaName, typeof(TokenHandler));
        await handler.InitializeAsync(scheme, context);
        return await handler.AuthenticateAsync();
    }

    private static TokenEvents SuccessEvents(Action<string> onToken) => new() {
        OnTokenReceived = context => {
            onToken(context.Token!);
            context.Principal = new System.Security.Claims.ClaimsPrincipal(
                new System.Security.Claims.ClaimsIdentity("test")
            );
            context.Success();
            return Task.CompletedTask;
        }
    };

    [Test]
    public async Task QueryToken_IsAuthenticated() {
        string? received = null;
        var result = await AuthenticateAsync(
            ctx => ctx.Request.QueryString = new QueryString("?$token=abc"),
            options => options.Events = SuccessEvents(token => received = token)
        );
        Assert.That(result.Succeeded, Is.True);
        Assert.That(received, Is.EqualTo("abc"));
    }

    [Test]
    public async Task QueryToken_MultipleValues_UsesFirstValue() {
        string? received = null;
        var result = await AuthenticateAsync(
            ctx => ctx.Request.Query = new QueryCollection(new System.Collections.Generic.Dictionary<string, StringValues> {
                ["$token"] = new StringValues(new[] { "first", "second" })
            }),
            options => options.Events = SuccessEvents(token => received = token)
        );
        Assert.That(result.Succeeded, Is.True);
        Assert.That(received, Is.EqualTo("first"));
    }

    [Test]
    public async Task AuthorizationHeader_IsAuthenticated() {
        string? received = null;
        var result = await AuthenticateAsync(
            ctx => ctx.Request.Headers.Authorization = "$token abc",
            options => options.Events = SuccessEvents(token => received = token)
        );
        Assert.That(result.Succeeded, Is.True);
        Assert.That(received, Is.EqualTo("abc"));
    }

    [Test]
    public async Task AuthorizationHeader_MultipleValues_UsesFirstValue() {
        string? received = null;
        var result = await AuthenticateAsync(
            ctx => ctx.Request.Headers.Authorization = new StringValues(new[] { "$token first", "$token second" }),
            options => options.Events = SuccessEvents(token => received = token)
        );
        Assert.That(result.Succeeded, Is.True);
        Assert.That(received, Is.EqualTo("first"));
    }

    [Test]
    public async Task NoToken_ReturnsNoResult() {
        var result = await AuthenticateAsync(_ => { });
        Assert.That(result.None, Is.True);
    }

    [Test]
    public async Task EventFail_ReturnsFail() {
        var result = await AuthenticateAsync(
            ctx => ctx.Request.QueryString = new QueryString("?$token=bad"),
            options => options.Events = new TokenEvents {
                OnTokenReceived = context => {
                    context.Fail("Invalid token!");
                    return Task.CompletedTask;
                }
            }
        );
        Assert.That(result.Failure, Is.Not.Null);
        Assert.That(result.Failure!.Message, Is.EqualTo("Invalid token!"));
    }

    [Test]
    public async Task EventWithoutResult_ReturnsNoResult() {
        var result = await AuthenticateAsync(
            ctx => ctx.Request.QueryString = new QueryString("?$token=abc"),
            options => options.Events = new TokenEvents()
        );
        Assert.That(result.None, Is.True);
    }

    [Test]
    public async Task CustomParamName_IsUsed() {
        string? received = null;
        var result = await AuthenticateAsync(
            ctx => ctx.Request.QueryString = new QueryString("?access_token=abc"),
            options => {
                options.ParamName = "access_token";
                options.Events = SuccessEvents(token => received = token);
            }
        );
        Assert.That(result.Succeeded, Is.True);
        Assert.That(received, Is.EqualTo("abc"));
    }

    private sealed class TestOptionsMonitor : IOptionsMonitor<TokenOptions> {
        private readonly TokenOptions options;

        public TestOptionsMonitor(TokenOptions options) {
            this.options = options;
        }

        public TokenOptions CurrentValue => options;

        public TokenOptions Get(string? name) => options;

        public IDisposable? OnChange(Action<TokenOptions, string?> listener) => null;
    }

}
