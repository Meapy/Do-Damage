namespace WorldServer.core
{
    // Hooks for the server's private part (source/Directory.Build.targets): empty without it.
    public static partial class Watching
    {
        static partial void OnStart(GameServer server);
        static partial void OnStop();

        public static void Start(GameServer server) => OnStart(server);
        public static void Stop() => OnStop();
    }
}
