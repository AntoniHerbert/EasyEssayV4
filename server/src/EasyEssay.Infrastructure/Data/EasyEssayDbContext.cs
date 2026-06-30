using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EasyEssay.Infrastructure.Data;

public class EasyEssayDbContext : DbContext, IUnitOfWork
{
    public EasyEssayDbContext(DbContextOptions<EasyEssayDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Essay> Essays => Set<Essay>();
    public DbSet<PeerReview> PeerReviews => Set<PeerReview>();
    public DbSet<EssayLike> EssayLikes => Set<EssayLike>();
    public DbSet<PeerReviewLike> PeerReviewLikes => Set<PeerReviewLike>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<CommunityMember> CommunityMembers => Set<CommunityMember>();
    public DbSet<CommunityTopic> CommunityTopics => Set<CommunityTopic>();
    public DbSet<TopicSubmission> TopicSubmissions => Set<TopicSubmission>();
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<UserMessage> UserMessages => Set<UserMessage>();
    public DbSet<ExploreItem> ExploreItems => Set<ExploreItem>();
    public DbSet<ExploreLike> ExploreLikes => Set<ExploreLike>();
    public DbSet<ExploreSave> ExploreSaves => Set<ExploreSave>();
    public DbSet<Inspiration> Inspirations => Set<Inspiration>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ====== USER ======
        b.Entity<User>(e => { e.ToTable("Users"); e.HasKey(x => x.Id); e.HasIndex(x => x.Username).IsUnique(); });
        b.Entity<UserProfile>(e =>
        {
            e.ToTable("UserProfiles"); e.HasKey(x => x.Id); e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne(x => x.Profile).HasForeignKey<UserProfile>(x => x.UserId);
            e.HasIndex(x => x.DisplayName); e.HasIndex(x => new { x.TotalEssays, x.Id });
        });

        // ====== ESSAY ======
        b.Entity<Essay>(e =>
        {
            e.ToTable("Essays"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.AuthorId, x.CreatedAt }); e.HasIndex(x => new { x.IsPublic, x.CreatedAt });
            e.OwnsMany(x => x.Rubric, r => r.ToJson());
        });
        b.Entity<EssayLike>(e =>
        {
            e.ToTable("EssayLikes"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.EssayId }).IsUnique();
            e.HasOne(x => x.Essay).WithMany(x => x.Likes).HasForeignKey(x => x.EssayId);
        });

        // ====== PEER REVIEW ======
        b.Entity<PeerReview>(e =>
        {
            e.ToTable("PeerReviews"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EssayId, x.CreatedAt }); e.HasIndex(x => new { x.EssayId, x.ReviewerId }).IsUnique();
            e.HasOne(x => x.Essay).WithMany(x => x.PeerReviews).HasForeignKey(x => x.EssayId);
            e.OwnsMany(x => x.RubricScores, r => r.ToJson());
            e.OwnsMany(x => x.Corrections, r => r.ToJson());
        });
        b.Entity<PeerReviewLike>(e =>
        {
            e.ToTable("PeerReviewLikes"); e.HasKey(x => x.Id);
            e.HasOne(x => x.Review).WithMany(x => x.Likes).HasForeignKey(x => x.ReviewId);
        });

        // ====== COMMUNITY ======
        b.Entity<Community>(e => { e.ToTable("Communities"); e.HasKey(x => x.Id); e.HasIndex(x => x.Code).IsUnique(); });
        b.Entity<CommunityMember>(e =>
        {
            e.ToTable("CommunityMembers"); e.HasKey(x => x.Id);
            e.HasOne(x => x.Community).WithMany(x => x.Members).HasForeignKey(x => x.CommunityId);
        });
        b.Entity<CommunityTopic>(e =>
        {
            e.ToTable("CommunityTopics"); e.HasKey(x => x.Id);
            e.HasOne(x => x.Community).WithMany(x => x.Topics).HasForeignKey(x => x.CommunityId);
        });
        b.Entity<TopicSubmission>(e =>
        {
            e.ToTable("TopicSubmissions"); e.HasKey(x => x.Id);
            e.HasOne(x => x.Topic).WithMany(x => x.Submissions).HasForeignKey(x => x.TopicId);
        });
        b.Entity<JoinRequest>(e =>
        {
            e.ToTable("JoinRequests"); e.HasKey(x => x.Id);
            e.HasOne(x => x.Community).WithMany(x => x.JoinRequests).HasForeignKey(x => x.CommunityId);
        });

        // ====== SOCIAL ======
        b.Entity<Friendship>(e => { e.ToTable("Friendships"); e.HasKey(x => x.Id); });
        b.Entity<UserMessage>(e => { e.ToTable("UserMessages"); e.HasKey(x => x.Id); });

        // ====== EXPLORE ======
        var exploreConverter = new ValueConverter<ExploreContentType, string>(
            v => v.ToString().ToLower(), v => Enum.Parse<ExploreContentType>(v, true));
        b.Entity<ExploreItem>(e =>
        {
            e.ToTable("ExploreItems"); e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion(exploreConverter);
            e.Property(x => x.Payload).HasColumnType("jsonb");
        });
        b.Entity<ExploreLike>(e =>
        {
            e.ToTable("ExploreLikes"); e.HasKey(x => x.Id);
            e.HasOne(x => x.ExploreItem).WithMany(x => x.Likes).HasForeignKey(x => x.ExploreItemId);
        });
        b.Entity<ExploreSave>(e =>
        {
            e.ToTable("ExploreSaves"); e.HasKey(x => x.Id);
            e.HasOne(x => x.ExploreItem).WithMany(x => x.Saves).HasForeignKey(x => x.ExploreItemId);
        });
        b.Entity<Inspiration>(e => { e.ToTable("Inspirations"); e.HasKey(x => x.Id); });
    }

    // IUnitOfWork implementation
    public async Task BeginTransactionAsync() => await Database.BeginTransactionAsync();
    public async Task CommitTransactionAsync() { await SaveChangesAsync(); await Database.CommitTransactionAsync(); }
    public async Task RollbackTransactionAsync() => await Database.RollbackTransactionAsync();
}
