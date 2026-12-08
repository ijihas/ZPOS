// EF Core mappings for users, memberships, branch access, roles, role permissions and refresh tokens.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Identity.Infrastructure;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", "identity");
        builder.ConfigureEntity();
        builder.Property(e => e.FullName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.HasIndex(e => e.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
        builder.Property(e => e.Username).HasMaxLength(32);
        builder.HasIndex(e => e.Username).IsUnique().HasFilter("\"Username\" IS NOT NULL");
        builder.Property(e => e.BusinessName).HasMaxLength(200);
        builder.Property(e => e.PhoneCountryCode).HasMaxLength(8);
        builder.Property(e => e.Phone).HasMaxLength(32);
        builder.Property(e => e.WhatsAppCountryCode).HasMaxLength(8);
        builder.Property(e => e.WhatsAppNumber).HasMaxLength(32);
        builder.Property(e => e.ReferralCode).HasMaxLength(20);
        builder.Property(e => e.PasswordHash).HasMaxLength(512);
        builder.Property(e => e.PreferredLanguage).HasMaxLength(5).IsRequired();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.ToTable(t => t.HasCheckConstraint("CK_users_email_or_username", "\"Email\" IS NOT NULL OR \"Username\" IS NOT NULL"));
    }
}

internal sealed class UserCompanyMembershipConfiguration : IEntityTypeConfiguration<UserCompanyMembership>
{
    public void Configure(EntityTypeBuilder<UserCompanyMembership> builder)
    {
        builder.ToTable("user_company_memberships", "identity");
        builder.ConfigureEntity();
        builder.HasIndex(e => new { e.UserId, e.CompanyId }).IsUnique();
        builder.HasIndex(e => e.CompanyId);
        builder.Property(e => e.PinHash).HasMaxLength(512);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Role>().WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserBranchAccessConfiguration : IEntityTypeConfiguration<UserBranchAccess>
{
    public void Configure(EntityTypeBuilder<UserBranchAccess> builder)
    {
        builder.ToTable("user_branch_access", "identity");
        builder.ConfigureBase();
        builder.HasIndex(e => new { e.MembershipId, e.BranchId }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        builder.HasOne<UserCompanyMembership>().WithMany().HasForeignKey(e => e.MembershipId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Branch>().WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", "identity");
        builder.ConfigureBase();
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.Property(e => e.MaxDiscountPercent).HasPrecision(5, 2);
        builder.Property(e => e.SystemRole).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(e => new { e.TenantId, e.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        builder.Ignore(e => e.IsSystem);
        builder.Ignore(e => e.IsOwner);
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions", "identity");
        builder.ConfigureBase();
        builder.Property(e => e.Permission).HasMaxLength(128).IsRequired();
        builder.HasIndex(e => new { e.RoleId, e.Permission }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        builder.HasOne<Role>().WithMany().HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", "identity");
        builder.ConfigureEntity();
        builder.Property(e => e.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(e => e.TokenHash).IsUnique();
        builder.HasIndex(e => e.FamilyId);
        builder.HasIndex(e => new { e.UserId, e.CompanyId });
        builder.Property(e => e.RevokedReason).HasMaxLength(32);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
