using NLog;
using System;
using System.IO;

namespace Shared.resources
{
    public class Resources : IDisposable
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public XmlData GameData { get; private set; } = new XmlData();
        public string ResourcePath { get; private set; }
        public AppSettings Settings { get; private set; } = new AppSettings();

        public Resources(string resourcePath, bool wServer)
        {
            Log.Info("Loading resources...");
            ResourcePath = Path.GetFullPath(resourcePath);

            Log.Info("Loading XmlData...");
            var xmlPath = $"{resourcePath}/xml";

            GameData.LoadXmls(xmlPath, "*.xml");
            GameData.LoadXmls(xmlPath, "*.dat");

            Log.Info("Loading Settings...");
            var settingsPath = $"{resourcePath}/data/init.xml";
            Settings.LoadSettings(settingsPath);

            if (wServer)
            {
                GameData.LoadMaps($"{resourcePath}/worlds");
                GameData.ValidateWorlds();
            }
        }

        public void Dispose()
        {
            ResourcePath = null;
            GameData = null;
            Settings = null;

            GC.SuppressFinalize(this);
        }
    }
}
