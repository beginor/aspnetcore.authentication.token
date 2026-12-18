using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using WebTest.Models;

namespace WebTest.Providers;

public class UserTokenProvider {

    private readonly IList<UserToken> tokens;

    public UserTokenProvider(IOptions<UserTokenOptions> options) {
        tokens = options.Value.Tokens;
    }

    public UserToken? GetById(string id) {
        if (id == null) {
            throw new ArgumentNullException(nameof(id));
        }
        var idBytes = Encoding.UTF8.GetBytes(id);
        return tokens.FirstOrDefault(tk => tk.Id != null &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(tk.Id), idBytes));
    }

}

public class UserTokenOptions {

    public IList<UserToken> Tokens { get; set; } = new List<UserToken>();

}
