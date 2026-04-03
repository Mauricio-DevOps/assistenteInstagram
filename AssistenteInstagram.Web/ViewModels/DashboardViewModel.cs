using System.Collections.Generic;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class DashboardViewModel
{
    public int PendingCount { get; init; }
    public IReadOnlyCollection<PendingRequestViewModel> PendingRequests { get; init; } = new List<PendingRequestViewModel>();
}
