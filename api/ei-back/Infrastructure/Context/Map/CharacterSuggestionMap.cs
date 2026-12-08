using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ei_back.Infrastructure.Context.Map;

public sealed class CharacterSuggestionMap() : BaseMap<CharacterSuggestion>("character_suggestions")
{
    public override void Configure(EntityTypeBuilder<CharacterSuggestion> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Id).HasDefaultValueSql(null).ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.OperationId).HasColumnName("operation_id");
        builder.Property(x => x.Language).HasColumnName("language");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
        builder.Property(x => x.GameName).HasColumnName("game_name").HasMaxLength(20);
        builder.Property(x => x.Race).HasColumnName("race");
        builder.Property(x => x.Strength).HasColumnName("strength");
        builder.Property(x => x.Dexterity).HasColumnName("dexterity");
        builder.Property(x => x.Intelligence).HasColumnName("intelligence");
        builder.Property(x => x.Constitution).HasColumnName("constitution");
        builder.Property(x => x.Charisma).HasColumnName("charisma");
        builder.Property(x => x.Wisdom).HasColumnName("wisdom");
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.UserId, x.OperationId }).IsUnique();
    }
}
