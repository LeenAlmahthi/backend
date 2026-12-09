using System.Collections.Concurrent;
namespace TrackUp.Api_.Infrastructure.Presence
{
    public class PresenceTracker
    {
        private readonly ConcurrentDictionary<string, HashSet<string>> _connections = new();

     public bool AddConnection(string userId, string connectionId)
        {
            var connections = _connections.GetOrAdd(
                userId,
                _ => new HashSet<string>()
            );

            lock (connections)
            {
                var wasOffline = connections.Count == 0;

                connections.Add(connectionId);

                return wasOffline;
            }
        }
        public bool RemoveConnection(string userId, string connectionId)
        {
            if (!_connections.TryGetValue(userId, out var connections))
                return false;

            lock (connections)
            {
                connections.Remove(connectionId);

                if (connections.Count == 0)
                {
                    _connections.TryRemove(userId, out _);
                    return true;
                }

                return false;
            }
        }
    }
}
