using System;
using Microsoft.AspNetCore.Authentication;

namespace Beginor.AspNetCore.Authentication.Token; 

public static class TokenExtensions {

    public static AuthenticationBuilder AddToken(this AuthenticationBuilder builder)
        => builder.AddToken(TokenOptions.DefaultSchemeName, _ => { });

    public static AuthenticationBuilder AddToken(this AuthenticationBuilder builder, Action<TokenOptions> configureOptions)
        => builder.AddToken(TokenOptions.DefaultSchemeName, configureOptions);

    public static AuthenticationBuilder AddToken(this AuthenticationBuilder builder, string authenticationScheme, Action<TokenOptions> configureOptions)
        => builder.AddToken(authenticationScheme, string.Empty, configureOptions);

    public static AuthenticationBuilder AddToken(this AuthenticationBuilder builder, string authenticationScheme, string displayName, Action<TokenOptions> configureOptions) {
        return builder.AddScheme<TokenOptions, TokenHandler>(authenticationScheme, displayName, configureOptions);
    }

}