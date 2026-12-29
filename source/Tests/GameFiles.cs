using System;
using System.IO;
using Shared.resources;

namespace Tests
{
    // The game's files, read once for every test. Only for reading: a test that changes them reads its own copy.
    internal static class GameFiles
    {
        private static readonly Lazy<Resources> Loaded = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true));

        public static Resources Resources => Loaded.Value;
    }
}
