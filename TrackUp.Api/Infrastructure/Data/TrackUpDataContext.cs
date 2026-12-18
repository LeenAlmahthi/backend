using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Auth;
using TrackUp.Api_.Domain.Model.Chat;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Domain.Model.Hackathon;

namespace TrackUp.Api_.Infrastructure.Data
{
    public class TrackUpDataContext : IdentityDbContext<ApplicationUser>
    {
        public TrackUpDataContext(
            DbContextOptions<TrackUpDataContext> options)
            : base(options)
        {
        }

        public DbSet<Hackathons> Hackathons => Set<Hackathons>();
        public DbSet<HackathonTranslation> HackathonTranslations => Set<HackathonTranslation>();

        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<Teams> Teams => Set<Teams>();
        public DbSet<TeamITFields> TeamITFields => Set<TeamITFields>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<SavedHackathon> SavedHackathons => Set<SavedHackathon>();
        public DbSet<ITField> ITFields => Set<ITField>();
        public DbSet<CourseTranslation> CourseTranslations => Set<CourseTranslation>();
        public DbSet<SavedCourse> SavedCourses => Set<SavedCourse>();
        public DbSet<CourseQuestion> CourseQuestions => Set<CourseQuestion>();
        public DbSet<CourseAnswer> CourseAnswers => Set<CourseAnswer>();
        public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
        public DbSet<TeamJoinRequest> TeamJoinRequests { get; set; }
        public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
        public DbSet<TeamMember> TeamMembers { get; set; }
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<Connection> Connections => Set<Connection>();
        public DbSet<UserITField> UserITFields => Set<UserITField>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);


            builder.Entity<Conversation>(entity =>
            {
                entity.HasKey(c => c.Id);

                // User One relationship
                entity.HasOne(c => c.UserOne)
                    .WithMany()
                    .HasForeignKey(c => c.UserOneId)
                    .OnDelete(DeleteBehavior.Restrict);

                // User Two relationship
                entity.HasOne(c => c.UserTwo)
                    .WithMany()
                    .HasForeignKey(c => c.UserTwoId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Prevent duplicate conversations
                entity.HasIndex(c => new
                {
                    c.UserOneId,
                    c.UserTwoId
                }).IsUnique();

                // Conversation -> Messages (One-to-Many)
                entity.HasMany(c => c.Messages)
                    .WithOne(m => m.Conversation)
                    .HasForeignKey(m => m.ConversationId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Message>(entity =>
            {
                entity.HasKey(m => m.Id);

                entity.Property(m => m.Content)
                    .IsRequired()
                    .HasMaxLength(2000);

                entity.Property(m => m.ClientMessageId)
                    .IsRequired();

                entity.HasIndex(m => new { m.SenderId, m.ClientMessageId })
                    .IsUnique();

                // Message -> Sender
                entity.HasOne(m => m.Sender)
                    .WithMany()
                    .HasForeignKey(m => m.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Connection>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Status)
                    .IsRequired()
                    .HasMaxLength(12);

                entity.Property(x => x.RequestedBy).IsRequired();
                entity.Property(x => x.UserLowId).IsRequired();
                entity.Property(x => x.UserHighId).IsRequired();
                entity.Property(x => x.RequestCycleId).IsRequired();

                entity.HasIndex(x => new { x.UserLowId, x.UserHighId })
                    .IsUnique();

                entity.HasIndex(x => x.RequestCycleId)
                    .IsUnique();

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserLowId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserHighId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.RequestedBy)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Connections_Status",
                        "\"Status\" IN ('pending', 'accepted', 'rejected', 'cancelled', 'disconnected')");
                    table.HasCheckConstraint(
                        "CK_Connections_UserPair",
                        "\"UserLowId\" < \"UserHighId\"");
                    table.HasCheckConstraint(
                        "CK_Connections_RequestedBy",
                        "\"RequestedBy\" = \"UserLowId\" OR \"RequestedBy\" = \"UserHighId\"");
                });
            });

            builder.Entity<TeamMember>(entity =>
            {
                entity.HasKey(x => new { x.TeamId, x.UserId });

                entity.HasOne(x => x.Team)
                    .WithMany(t => t.TeamMembers)
                    .HasForeignKey(x => x.TeamId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<SavedHackathon>(entity =>
            {
                entity.HasKey(x => new { x.UserId, x.HackathonId });
            });

            builder.Entity<TeamJoinRequest>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.RequesterUserId)
                    .IsRequired();

                entity.Property(x => x.Note)
                    .HasMaxLength(500);

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.HasOne(x => x.Team)
                    .WithMany()
                    .HasForeignKey(x => x.TeamId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Requester)
                    .WithMany()
                    .HasForeignKey(x => x.RequesterUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.TeamOwner)
                        .WithMany()
                        .HasForeignKey(x => x.TeamOwnerId)
                        .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ITField)
                    .WithMany()
                    .HasForeignKey(x => x.ITFieldId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Hackathons>()
                .HasMany(h => h.ITFields)
                .WithMany(i => i.Hackathons)
                .UsingEntity(j => j.ToTable("HackathonITFields"));
            builder.Entity<Hackathons>(entity =>
            {
                entity.HasOne(hackathon => hackathon.ImageMedia)
                    .WithMany()
                    .HasForeignKey(hackathon => hackathon.ImageId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<HackathonTranslation>(entity =>
            {
                entity.HasKey(t => new
                {
                    t.HackathonId,
                    t.LanguageCode
                });

                entity.HasOne(t => t.Hackathons)
                    .WithMany(h => h.Translations)
                    .HasForeignKey(t => t.HackathonId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<Teams>(entity =>
            {
                entity.ToTable("teams");
                entity.HasKey(team => team.Id);
                entity.Property(team => team.Id).HasColumnName("id");
                entity.Property(team => team.HackthonId).HasColumnName("hackthon_id");
                entity.Property(team => team.OwnerId).HasColumnName("owner_id");
                entity.Property(team => team.TeamName).HasColumnName("team_name").HasMaxLength(150).IsRequired();
                entity.Property(team => team.Description).HasColumnName("description").HasMaxLength(1000);
                entity.Property(team => team.TeamSize).HasColumnName("team_size");
                entity.HasMany(team => team.Skills)
                    .WithOne(skill => skill.Team)
                    .HasForeignKey(skill => skill.TeamId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(user => user.AccountStatus).HasColumnName("account_status").HasMaxLength(12).HasDefaultValue("active").IsRequired();
                entity.Property(user => user.Bio).HasColumnName("bio").HasMaxLength(500);
                entity.Property(user => user.ProfessionalPosition).HasColumnName("professional_position").HasMaxLength(150);
                entity.Property(user => user.LinkedInUrl).HasColumnName("linkedin_url");
                entity.Property(user => user.GitHubUrl).HasColumnName("github_url");
                entity.Property(user => user.PortfolioUrl).HasColumnName("portfolio_url");
                entity.Property(user => user.AvatarMediaId).HasColumnName("avatar_id");
                entity.HasIndex(user => user.AvatarMediaId).IsUnique().HasDatabaseName("ix_asp_net_users_avatar_id");
                entity.HasOne(user => user.AvatarMedia)
                    .WithMany(file => file.AvatarUsers)
                    .HasForeignKey(user => user.AvatarMediaId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable(table => table.HasCheckConstraint("CK_AspNetUsers_AccountStatus", "account_status IN ('active', 'suspended', 'deleted')"));
            });

            builder.Entity<UserITField>(entity =>
            {
                entity.ToTable("user_it_fields");
                entity.HasKey(link => new { link.UserId, link.ITFieldId });
                entity.Property(link => link.UserId).HasColumnName("user_id");
                entity.Property(link => link.ITFieldId).HasColumnName("it_field_id");
                entity.HasOne(link => link.User)
                    .WithMany(user => user.UserITFields)
                    .HasForeignKey(link => link.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(link => link.ITField)
                    .WithMany(field => field.UserITFields)
                    .HasForeignKey(link => link.ITFieldId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(link => link.ITFieldId).HasDatabaseName("ix_user_it_fields_it_field_id");
            });

            builder.Entity<RefreshToken>(entity =>
            {
                entity.HasKey(token => token.Id);

                entity.HasIndex(token => token.TokenHash)
                    .IsUnique();

                entity.Property(token => token.TokenHash)
                    .IsRequired();

                entity.HasOne(token => token.User)
                    .WithMany()
                    .HasForeignKey(token => token.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ITField>(entity =>
            {
                entity.ToTable("it_fields");
                entity.HasKey(field => field.Id);
                entity.Property(field => field.Id).HasColumnName("id");
                entity.Property(field => field.Code).HasColumnName("code").HasMaxLength(80).IsRequired();
                entity.Property(field => field.NameEn).HasColumnName("name_en").HasMaxLength(150).IsRequired();
                entity.Property(field => field.NameAr).HasColumnName("name_ar").HasMaxLength(150);
                entity.Property(field => field.NameFr).HasColumnName("name_fr").HasMaxLength(150);
                entity.Property(field => field.IsActive).HasColumnName("is_active").HasDefaultValue(true);
                entity.HasIndex(field => field.Code).IsUnique();
            });

            builder.Entity<Course>(entity =>
            {
                entity.ToTable("courses", table =>
                {   // like a if statement or check in the cmd in postgres 
                    table.HasCheckConstraint("CK_courses_course_type", "course_type IN ('course', 'workshop', 'bootcamp')");
                    table.HasCheckConstraint("CK_courses_delivery_method", "delivery_method IN ('online', 'onsite', 'hybrid')");
                    table.HasCheckConstraint("CK_courses_price", "(is_free AND price = 0) OR (NOT is_free AND ((price IS NULL AND currency IS NULL) OR (price > 0 AND currency IS NOT NULL)))");
                    table.HasCheckConstraint("CK_courses_currency", "(price IS NULL AND currency IS NULL) OR is_free OR currency IS NOT NULL");
                    table.HasCheckConstraint("CK_courses_dates", "starts_at IS NULL OR ends_at IS NULL OR starts_at < ends_at");
                });
                entity.HasKey(course => course.Id);
                entity.Property(course => course.Id).HasColumnName("id");
                entity.Property(course => course.TitleEn).HasColumnName("title_en").HasMaxLength(150).IsRequired();
                entity.Property(course => course.DescriptionEn).HasColumnName("description_en").HasMaxLength(10000).IsRequired();
                entity.Property(course => course.Provider).HasColumnName("provider").HasMaxLength(150).IsRequired();
                entity.Property(course => course.CourseType).HasColumnName("course_type").HasMaxLength(10).IsRequired();
                entity.Property(course => course.ITFieldId).HasColumnName("it_field_id");
                entity.Property(course => course.DeliveryMethod).HasColumnName("delivery_method").HasMaxLength(6).IsRequired();
                entity.Property(course => course.Level).HasColumnName("level").HasMaxLength(20);
                entity.Property(course => course.IsFree).HasColumnName("is_free");
                entity.Property(course => course.Price).HasColumnName("price").HasPrecision(12, 2);
                entity.Property(course => course.Currency).HasColumnName("currency").HasMaxLength(3);
                entity.Property(course => course.ExternalUrl).HasColumnName("external_url").IsRequired();
                entity.Property(course => course.StartsAt).HasColumnName("starts_at");
                entity.Property(course => course.EndsAt).HasColumnName("ends_at");
                entity.Property(course => course.EventTimezone).HasColumnName("event_timezone").HasMaxLength(100);
                entity.Property(course => course.Location).HasColumnName("location").HasMaxLength(300);
                entity.Property(course => course.DurationText).HasColumnName("duration_text").HasMaxLength(150);
                entity.Property(course => course.Prerequisites).HasColumnName("prerequisites");
                entity.Property(course => course.ImageId).HasColumnName("image_id");
                entity.Property(course => course.IsPublished).HasColumnName("is_published").HasDefaultValue(true);
                entity.Property(course => course.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
                entity.Property(course => course.UpdatedAt).HasColumnName("updated_at");
                entity.HasIndex(course => new { course.IsPublished, course.CreatedAt, course.Id }).HasDatabaseName("ix_courses_published_created_id");
                entity.HasIndex(course => course.ITFieldId).HasDatabaseName("ix_courses_it_field_id");
                entity.HasIndex(course => course.ImageId).HasDatabaseName("ix_courses_image_id");
                entity.HasOne(course => course.ITField).WithMany(field => field.Courses)
                    .HasForeignKey(course => course.ITFieldId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(course => course.ImageMedia).WithMany(file => file.Courses)
                    .HasForeignKey(course => course.ImageId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<MediaFile>(entity =>
            {
                entity.ToTable("media_files", table =>
                {
                    table.HasCheckConstraint("CK_media_files_media_type", "media_type IN ('image/jpeg', 'image/png', 'image/webp')");
                    table.HasCheckConstraint("CK_media_files_size", "size_bytes > 0");
                    table.HasCheckConstraint("CK_media_files_purpose", "purpose IN ('avatar', 'course', 'hackathon')");
                });
                entity.HasKey(file => file.Id);
                entity.Property(file => file.Id).HasColumnName("id");
                entity.Property(file => file.StorageKey).HasColumnName("storage_key").IsRequired();
                entity.Property(file => file.MediaType).HasColumnName("media_type").HasMaxLength(30).IsRequired();
                entity.Property(file => file.SizeBytes).HasColumnName("size_bytes").IsRequired();
                entity.Property(file => file.Purpose).HasColumnName("purpose").HasMaxLength(20).IsRequired();
                entity.Property(file => file.UploadedBy).HasColumnName("uploaded_by");
                entity.Property(file => file.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
                entity.HasIndex(file => file.StorageKey).IsUnique().HasDatabaseName("ix_media_files_storage_key");
                entity.HasIndex(file => file.UploadedBy).HasDatabaseName("ix_media_files_uploaded_by");
                entity.HasOne(file => file.Uploader).WithMany().HasForeignKey(file => file.UploadedBy).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<CourseTranslation>(entity =>
            {
                entity.ToTable("course_translations");
                entity.HasKey(translation => new { translation.CourseId, translation.LanguageCode });
                entity.Property(translation => translation.CourseId).HasColumnName("course_id");
                entity.Property(translation => translation.LanguageCode).HasColumnName("language_code").HasMaxLength(2).IsRequired();
                entity.Property(translation => translation.Title).HasColumnName("title").HasMaxLength(150);
                entity.Property(translation => translation.Description).HasColumnName("description").HasMaxLength(10000);
                entity.Property(translation => translation.Provider).HasColumnName("provider").HasMaxLength(150);
                entity.Property(translation => translation.Location).HasColumnName("location").HasMaxLength(300);
                entity.Property(translation => translation.DurationText).HasColumnName("duration_text").HasMaxLength(150);
                entity.Property(translation => translation.Prerequisites).HasColumnName("prerequisites");
                entity.ToTable(table => table.HasCheckConstraint("CK_course_translations_language", "language_code IN ('ar', 'fr')"));
                entity.HasOne(translation => translation.Course).WithMany(course => course.Translations)
                    .HasForeignKey(translation => translation.CourseId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SavedCourse>(entity =>
            {
                entity.ToTable("saved_courses");
                entity.HasKey(saved => new { saved.UserId, saved.CourseId });
                entity.Property(saved => saved.UserId).HasColumnName("user_id");
                entity.Property(saved => saved.CourseId).HasColumnName("course_id");
                entity.Property(saved => saved.SavedAt).HasColumnName("saved_at").HasDefaultValueSql("now()");
                entity.HasIndex(saved => saved.CourseId).HasDatabaseName("ix_saved_courses_course_id");
                entity.HasOne(saved => saved.User).WithMany().HasForeignKey(saved => saved.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(saved => saved.Course).WithMany(course => course.SavedCourses).HasForeignKey(saved => saved.CourseId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<CourseQuestion>(entity =>
            {
                entity.ToTable("course_questions");
                entity.HasKey(question => question.Id);
                entity.Property(question => question.Id).HasColumnName("id");
                entity.Property(question => question.CourseId).HasColumnName("course_id");
                entity.Property(question => question.UserId).HasColumnName("user_id");
                entity.Property(question => question.Body).HasColumnName("body").HasMaxLength(2000).IsRequired();
                entity.Property(question => question.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
                entity.Property(question => question.UpdatedAt).HasColumnName("updated_at");
                entity.Property(question => question.RemovedAt).HasColumnName("removed_at");
                entity.Property(question => question.RemovedBy).HasColumnName("removed_by");
                entity.Property(question => question.RemovalReason).HasColumnName("removal_reason");
                entity.HasIndex(question => new { question.CourseId, question.CreatedAt }).HasDatabaseName("ix_course_questions_course_created");
                entity.HasIndex(question => question.UserId).HasDatabaseName("ix_course_questions_user_id");
                entity.HasOne(question => question.Course).WithMany(course => course.Questions).HasForeignKey(question => question.CourseId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(question => question.User).WithMany().HasForeignKey(question => question.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(question => question.RemovedByUser).WithMany().HasForeignKey(question => question.RemovedBy).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<CourseAnswer>(entity =>
            {
                entity.ToTable("course_answers");
                entity.HasKey(answer => answer.Id);
                entity.Property(answer => answer.Id).HasColumnName("id");
                entity.Property(answer => answer.QuestionId).HasColumnName("question_id");
                entity.Property(answer => answer.UserId).HasColumnName("user_id");
                entity.Property(answer => answer.Body).HasColumnName("body").HasMaxLength(2000).IsRequired();
                entity.Property(answer => answer.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
                entity.Property(answer => answer.UpdatedAt).HasColumnName("updated_at");
                entity.Property(answer => answer.RemovedAt).HasColumnName("removed_at");
                entity.Property(answer => answer.RemovedBy).HasColumnName("removed_by");
                entity.Property(answer => answer.RemovalReason).HasColumnName("removal_reason");
                entity.HasIndex(answer => new { answer.QuestionId, answer.CreatedAt }).HasDatabaseName("ix_course_answers_question_created");
                entity.HasIndex(answer => answer.UserId).HasDatabaseName("ix_course_answers_user_id");
                entity.HasOne(answer => answer.Question).WithMany(question => question.Answers).HasForeignKey(answer => answer.QuestionId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(answer => answer.User).WithMany().HasForeignKey(answer => answer.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(answer => answer.RemovedByUser).WithMany().HasForeignKey(answer => answer.RemovedBy).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ApiKey>(entity =>
            {
                entity.ToTable("api_keys");
                entity.HasKey(key => key.Id);
                entity.Property(key => key.Id).HasColumnName("id");
                entity.Property(key => key.Label).HasColumnName("label").HasMaxLength(150).IsRequired();
                entity.Property(key => key.KeyPrefix).HasColumnName("key_prefix").HasMaxLength(20).IsRequired();
                entity.Property(key => key.KeyHash).HasColumnName("key_hash").HasMaxLength(128).IsRequired();
                entity.Property(key => key.AccessScope).HasColumnName("access_scope").HasMaxLength(10).IsRequired();
                entity.Property(key => key.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
                entity.Property(key => key.RevokedAt).HasColumnName("revoked_at");
                entity.Property(key => key.CreatedBy).HasColumnName("created_by");
                entity.HasIndex(key => key.KeyPrefix).IsUnique().HasDatabaseName("ix_api_keys_key_prefix");
                entity.HasIndex(key => key.KeyHash).IsUnique().HasDatabaseName("ix_api_keys_key_hash");
                entity.ToTable(table => table.HasCheckConstraint("CK_api_keys_scope", "access_scope IN ('read', 'management')"));
                entity.HasOne(key => key.CreatedByUser).WithMany().HasForeignKey(key => key.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
