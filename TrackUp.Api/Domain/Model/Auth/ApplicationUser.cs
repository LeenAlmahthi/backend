using Microsoft.AspNetCore.Identity;
using TrackUp.Api_.Domain.Model.Auth;
using TrackUp.Api_.Domain.Model.Courses;

namespace TrackUp.Api_.Domain.Model
{
    public class ApplicationUser : IdentityUser
    {
        //IdentityUser already gives you:   صح! هذا الكلاس بيمثّل المستخدم في تطبيقنا، وبحدد البيانات اللي بدنا نخزّنها لكل مستخدم، مثل
        //                                  FirstName وLastName،  IdentityUser with a  الإضافة للخصائص الموروثة  ex:  Id وEmail وUserName وPasswordHash.                             
        //Id
        //UserName
        //Email
        //PasswordHash
        //PhoneNumber
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? EmailConfirmationTokenHash { get; set; }
        public DateTime? EmailConfirmationTokenExpiresAt { get; set; }
        public DateTime? LastConfirmationEmailSentAt { get; set; }
        public string AccountStatus { get; set; } = "active";

        public string? Bio { get; set; }
        public string? ProfessionalPosition { get; set; }
        public string? LinkedInUrl { get; set; }
        public string? GitHubUrl { get; set; }
        public string? PortfolioUrl { get; set; }

        public Guid? AvatarMediaId { get; set; }
        public MediaFile? AvatarMedia { get; set; }

        public ICollection<UserITField> UserITFields { get; set; } = new List<UserITField>();
    }
}
