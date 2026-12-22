using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ei_back.Infrastructure.Context.Map;

internal sealed class SubscriptionNoticeMap : IEntityTypeConfiguration<SubscriptionNotice>
{
    public void Configure(EntityTypeBuilder<SubscriptionNotice> builder)
    {
        SparkMap.SetNames(builder, "subscription_notice");
        builder.HasKey(x => x.Key);
        builder.HasIndex(x => x.DueAt).HasFilter("sent_at IS NULL AND NOT canceled");
    }
}
