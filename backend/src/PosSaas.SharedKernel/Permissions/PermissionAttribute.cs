// Endpoint metadata naming the permission required to call it; enforced by a future authorization handler.
namespace PosSaas.SharedKernel.Permissions;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class PermissionAttribute(string name) : Attribute
{
    /// <summary>Permission key in "module.resource.action" form, e.g. "orders.refund".</summary>
    public string Name { get; } = name;

    /// <summary>Claim type under which granted permissions are carried in the JWT.</summary>
    public const string ClaimType = "permission";
}
