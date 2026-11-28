using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Cards;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class CardReviewConfiguration : IEntityTypeConfiguration<CardReview>
{
    public void Configure(EntityTypeBuilder<CardReview> builder)
    {
        builder.Property(review => review.Rating).HasConversion<string>();
        builder.HasIndex(review => new { review.CardId, review.ReviewedAt });

        builder.HasOne<Card>()
            .WithMany()
            .HasForeignKey(review => review.CardId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
