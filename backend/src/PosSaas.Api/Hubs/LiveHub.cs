// Real-time hub (KOT updates, order status, sync nudges); clients join their company's group.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PosSaas.SharedKernel;

namespace PosSaas.Api.Hubs;

[Authorize]
public sealed class LiveHub(ITenantContext tenantContext) : Hub
{
    public static string CompanyGroup(Guid companyId) => $"company:{companyId}";

    public override async Task OnConnectedAsync()
    {
        if (tenantContext.HasCompany)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, CompanyGroup(tenantContext.TenantId));
        }
        await base.OnConnectedAsync();
    }
}
