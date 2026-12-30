using System;
using System.IO;
using System.Threading;
using Shared.database;

namespace App
{
    /// <summary>
    /// Takes the game's chat off the Redis queue the world servers put it on (ChatLog) and keeps it
    /// for the staff dashboard's Chat tab, in logs/chat (the logs folder lasts through deploys).
    /// </summary>
    public sealed class ChatService
    {
        private readonly CoreService _core;
        private readonly Timer _timer;
        private int _busy;

        public ChatArchive Archive { get; }

        public ChatService(CoreService core)
        {
            _core = core;
            Archive = new ChatArchive(Path.Combine(core.Config.serverSettings.logFolder, "chat"), DateTime.UtcNow);
            _timer = new Timer(_ => Collect(), null, 1000, 1000);
        }

        private void Collect()
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1)
                return;
            try
            {
                Archive.Append(ChatLog.Take(_core.Database.Conn), DateTime.UtcNow);
            }
            catch (Exception e)
            {
                _core.Logger.Warn(e, "Chat: lines not kept");
            }
            finally
            {
                Volatile.Write(ref _busy, 0);
            }
        }
    }
}
