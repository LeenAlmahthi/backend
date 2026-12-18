namespace TrackUp.Api_.Infrastructure.Presence;

public sealed class PresenceTracker
{
    private readonly object gate = new();
    private readonly Dictionary<string, HashSet<string>> sessions = new();

    public bool IsOnline(string userId)
    {
        lock (gate) return sessions.ContainsKey(userId);
    }

    public bool AddConnection(string userId, string connectionId)
    {
        lock (gate)
        {
            if (sessions.TryGetValue(userId, out var active))
            {
                active.Add(connectionId);
                return false;
            }
            sessions.Add(userId, new HashSet<string> { connectionId });
            return true;
        }
    }

    public bool RemoveConnection(string userId, string connectionId)
    {
        lock (gate)
        {
            if (!sessions.TryGetValue(userId, out var active) ||
                !active.Remove(connectionId) || active.Count != 0) return false;
            return sessions.Remove(userId);
        }
    }
}
