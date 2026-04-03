using System;
using System.Collections.Generic;

namespace AssistenteInstagram.Domain.ValueObjects;

public sealed class InstagramAccessToken : ValueObject
{
    private InstagramAccessToken() { Token = string.Empty; }
    public InstagramAccessToken(string token, DateTime? expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Token inválido", nameof(token));
        }

        Token = token;
        ExpiresAtUtc = expiresAtUtc;
    }

    public string Token { get; }
    public DateTime? ExpiresAtUtc { get; }

    public bool IsExpired(DateTime referenceUtc) => ExpiresAtUtc.HasValue && referenceUtc >= ExpiresAtUtc.Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Token;
        yield return ExpiresAtUtc;
    }
}
