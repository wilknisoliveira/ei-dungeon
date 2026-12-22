using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ei_back.Infrastructure.Context.Map;

internal sealed class PremiumMap : IEntityTypeConfiguration<PremiumPayment>,
    IEntityTypeConfiguration<PremiumAccount>, IEntityTypeConfiguration<BillingReceipt>
{
    public void Configure(EntityTypeBuilder<PremiumPayment> builder)
    {
        builder.HasKey(x => x.GrantId);
        builder.HasOne(x => x.Grant).WithOne().HasForeignKey<PremiumPayment>(x => x.GrantId);
        builder.HasIndex(x => x.InvoiceId).IsUnique();
        builder.HasIndex(x => x.PaymentIntentId).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.PaidAt });
        SparkMap.SetNames(builder, "premium_payment");
    }

    public void Configure(EntityTypeBuilder<PremiumAccount> builder)
    {
        builder.HasKey(x => x.UserId);
        builder.HasIndex(x => x.CustomerId).IsUnique();
        builder.HasIndex(x => x.SubscriptionId).IsUnique();
        SparkMap.SetNames(builder, "premium_account");
    }

    public void Configure(EntityTypeBuilder<BillingReceipt> builder)
    {
        builder.HasKey(x => x.Id);
        SparkMap.SetNames(builder, "billing_receipt");
    }
}
