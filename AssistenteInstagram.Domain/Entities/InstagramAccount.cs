using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.ValueObjects;

namespace AssistenteInstagram.Domain.Entities;

public class InstagramAccount : AuditableEntity
{
    public Guid UserId { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string ExternalId { get; private set; } = string.Empty;
    public InstagramAccessToken? AccessToken { get; private set; }
    public bool IsVerified { get; private set; }
    public User? User { get; private set; }

    public void LinkToken(InstagramAccessToken token)
    {
        AccessToken = token;
        Touch();
    }

    public void MarkVerified(bool value)
    {
        IsVerified = value;
        Touch();
    }
}
