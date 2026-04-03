using System.Collections.Generic;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class ApprovalListViewModel
{
    public IReadOnlyCollection<PendingRequestViewModel> Items { get; init; } = new List<PendingRequestViewModel>();
}
