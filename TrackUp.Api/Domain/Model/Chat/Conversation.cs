namespace TrackUp.Api_.Domain.Model.Chat
{
    public class Conversation
    {
            public Guid Id { get; set; }

            public string UserOneId { get; set; } = null!;
            public ApplicationUser UserOne { get; set; } = null!;

            public string UserTwoId { get; set; } = null!;
            public ApplicationUser UserTwo { get; set; } = null!;

            public ICollection<Message> Messages { get; set; }
                = new List<Message>();

            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
