using Microsoft.EntityFrameworkCore;

namespace Cinema.Chat.Data;

internal sealed class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
{
    private const string AttachmentsTable = "ChatAttachments";

    public DbSet<ChatMessage> Messages => Set<ChatMessage>();

    public DbSet<ChatAttachment> Attachments => Set<ChatAttachment>();

    public DbSet<MovieReplica> Movies => Set<MovieReplica>();

    public DbSet<UserReplica> Users => Set<UserReplica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovieReplica>(movie =>
        {
            movie.ToTable("Movies");
            movie.HasKey(m => m.Id);
            movie.Property(m => m.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<UserReplica>(user =>
        {
            user.ToTable("Users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<ChatMessage>(message =>
        {
            message.ToTable("ChatMessages");
            message.HasKey(m => m.Id);
            message.HasOne(m => m.Movie)
                .WithMany()
                .HasForeignKey(m => m.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
            message.HasOne(m => m.Author)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            message.HasIndex(m => new { m.MovieId, m.PostedDateTime });
        });

        modelBuilder.Entity<ChatAttachment>(attachment =>
        {
            attachment.ToTable(AttachmentsTable);
            attachment.HasKey(a => a.Id);
            attachment.HasOne(a => a.ChatMessage)
                .WithMany(m => m.Attachments)
                .HasForeignKey(a => a.ChatMessageId)
                .OnDelete(DeleteBehavior.Cascade);
            attachment.HasOne(a => a.Data)
                .WithOne()
                .HasForeignKey<ChatAttachmentData>(d => d.Id);
            attachment.Navigation(a => a.Data).IsRequired();
        });

        modelBuilder.Entity<ChatAttachmentData>(data =>
        {
            data.ToTable(AttachmentsTable);
            data.HasKey(d => d.Id);
        });
    }
}
