// Seeds the platform admin (from configuration) and, when enabled, the demo account "Fresh Mart Trading" with one company
// (UAE, AED, VAT; Laundry enabled next to the always-on Inventory & Accounts), two branches and demo staff. Idempotent:
// existing rows are left alone.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Application;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.ModuleRegistry.Application;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.SharedKernel.Permissions;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Api.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Run the seeder at startup. Off unless configured (Development turns it on).</summary>
    public bool Enabled { get; set; }

    public bool DemoData { get; set; }
    public PlatformAdminOptions PlatformAdmin { get; set; } = new();
    public string DemoPassword { get; set; } = string.Empty;
}

public sealed class PlatformAdminOptions
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = "Platform Admin";
}

public sealed class DevDataSeeder(IServiceProvider services, ILogger<DevDataSeeder> logger)
{
    public const string DemoBusinessName = "Fresh Mart Trading";
    public const string DemoCompanyName = "Fresh Mart Trading";
    public const string DemoOwnerEmail = "owner@freshmart.demo";

    public async Task SeedAsync(SeedOptions options, CancellationToken ct = default)
    {
        await using (var scope = services.CreateAsyncScope())
        {
            await SeedPlatformAdminAsync(scope.ServiceProvider, options.PlatformAdmin, ct);
        }

        if (options.DemoData)
        {
            await using var scope = services.CreateAsyncScope();
            await SeedDemoCompanyAsync(scope.ServiceProvider, options.DemoPassword, ct);
        }
    }

    private async Task SeedPlatformAdminAsync(IServiceProvider sp, PlatformAdminOptions admin, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(admin.Email) || string.IsNullOrWhiteSpace(admin.Password))
        {
            logger.LogWarning("Seed:PlatformAdmin email/password not configured; no platform admin seeded.");
            return;
        }

        var db = sp.GetRequiredService<AppDbContext>();
        var email = AuthService.Normalize(admin.Email);
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is not null)
        {
            if (!user.IsPlatformAdmin)
            {
                user.IsPlatformAdmin = true;
                await db.SaveChangesAsync(ct);
            }
            return;
        }

        user = new User { FullName = admin.FullName, Email = email, IsPlatformAdmin = true };
        user.PasswordHash = sp.GetRequiredService<IPasswordHasher<User>>().HashPassword(user, admin.Password);
        db.Add(user);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded platform admin {Email}", email);
    }

    private async Task SeedDemoCompanyAsync(IServiceProvider sp, string password, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        if (await db.Set<Company>().AnyAsync(c => c.Name == DemoCompanyName, ct)) return;
        if (PasswordPolicy.Check(password).Count > 0)
        {
            logger.LogWarning("Seed:DemoPassword does not meet the password rules; demo data skipped.");
            return;
        }

        var auth = sp.GetRequiredService<AuthService>();
        var owner = await db.Set<User>().FirstOrDefaultAsync(u => u.Email == DemoOwnerEmail, ct);
        if (owner is null)
        {
            var signup = await auth.SignupAsync(new SignupRequest(DemoBusinessName, DemoOwnerEmail, "+971", "50 123 4567", password, password), ct);
            owner = await db.Set<User>().FirstAsync(u => u.Id == signup.Value.UserId, ct);
        }

        var tenant = sp.GetRequiredService<TenantContext>();
        tenant.SetUser(owner.Id);
        var company = (await sp.GetRequiredService<OnboardingService>().CreateCompanyAsync(
            new CreateCompanyRequest(DemoCompanyName, "AE", Industry: "supermarket", TaxRegistrationNo: "100234567800003",
                Address: "Al Rigga Road, Deira, Dubai"), owner.Id, ct)).Value;

        tenant.SetCompany(company.Id, branchId: null);
        await sp.GetRequiredService<ModuleService>().EnableAsync(ModuleCatalogue.Laundry, ct);
        var second = (await sp.GetRequiredService<BranchService>().CreateAsync(
            new SaveBranchRequest("Al Barsha", Address: "Al Barsha 1, Dubai", Phone: "+971 4 000 0002"), ct)).Value;
        var headOffice = (await db.Set<Branch>().FirstAsync(b => b.IsHeadOffice, ct)).Id;

        var roles = await db.Set<Role>().ToDictionaryAsync(r => r.SystemRole!.Value, r => r.Id, ct);
        var staff = sp.GetRequiredService<StaffService>();
        await staff.CreateAsync(new CreateStaffRequest("Meera Manager", roles[SystemRole.Manager], Email: "manager@freshmart.demo",
            Password: password, Pin: "1111", AllBranches: true), ct);
        await staff.CreateAsync(new CreateStaffRequest("Rahul Cashier", roles[SystemRole.Cashier], Username: "rahul.cashier",
            Password: password, Pin: "2222", BranchIds: [headOffice]), ct);
        await staff.CreateAsync(new CreateStaffRequest("Sara Staff", roles[SystemRole.Staff], Username: "sara.staff",
            Pin: "3333", BranchIds: [second.Id]), ct);

        logger.LogInformation("Seeded demo company {Company} ({Code}) with 2 branches and 3 staff", company.Name, company.Code);
    }
}
