using System;

namespace WorldServer.networking
{
    /// <summary>
    /// A connection is sent to another world once. The client follows the first Reconnect it reads and
    /// closes this connection, so a second one (the portal pressed twice before the first came back)
    /// would only replace the key it is on its way with: "Invalid reconnect key." Should the client
    /// still be here once that key has run out, it can be sent again.
    /// </summary>
    public sealed class Departure
    {
        /// <summary>How long a Reconnect's key is good for (ConnectionManager).</summary>
        public static readonly TimeSpan KeyLasts = TimeSpan.FromSeconds(15);

        private readonly object _lock = new object();
        private long? _sentAt;

        /// <summary>Whether to send the client off now, at `now` ms: not while it's already on its way.</summary>
        public bool Take(long now)
        {
            lock (_lock) // a hand-over sends players off from another thread than their world's
            {
                if (_sentAt is { } at && now - at < KeyLasts.TotalMilliseconds)
                    return false;
                _sentAt = now;
                return true;
            }
        }

        /// <summary>For the next connection: clients are pooled.</summary>
        public void Reset()
        {
            lock (_lock)
                _sentAt = null;
        }
    }
}
