using System.Collections.Generic;
using AssistenteInstagram.Domain.Abstractions;

namespace AssistenteInstagram.Domain.Entities;

public class User : AuditableEntity, IAggregateRoot
{
    private readonly List<InstagramAccount> _instagramAccounts = new();
    private readonly List<ActionRequest> _actionRequests = new();
    private readonly List<Notification> _notifications = new();

    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<InstagramAccount> InstagramAccounts => _instagramAccounts.AsReadOnly();
    public IReadOnlyCollection<ActionRequest> ActionRequests => _actionRequests.AsReadOnly();
    public IReadOnlyCollection<Notification> Notifications => _notifications.AsReadOnly();

    public void UpdateProfile(string fullName, string email)
    {
        FullName = fullName;
        Email = email;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }
}
