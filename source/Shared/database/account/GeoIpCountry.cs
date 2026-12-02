using MaxMind.Db;
using MaxMind.GeoIP2;
using MaxMind.GeoIP2.Exceptions;
using NLog;
using System;
using System.IO;
using System.Net;

namespace Shared.database.account
{
    public static class GeoIpCountry
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly Lazy<DatabaseReader> Reader = new(CreateReader);

        public static string Lookup(string ip)
        {
            if (!IPAddress.TryParse(ip, out var address))
                return null;

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            try
            {
                var country = Reader.Value?.Country(address).Country?.IsoCode;
                return string.IsNullOrWhiteSpace(country) ? null : country.ToUpperInvariant();
            }
            catch (AddressNotFoundException)
            {
                return null;
            }
        }

        private static DatabaseReader CreateReader()
        {
            var path = Environment.GetEnvironmentVariable("BSK_GEOIP_DATABASE");
            if (string.IsNullOrWhiteSpace(path))
                path = Path.Combine(AppContext.BaseDirectory, "GeoLite2-Country.mmdb");

            if (!File.Exists(path))
            {
                Log.Warn("GeoIP country database not found at {0}; account country tracking is unavailable.", path);
                return null;
            }

            try
            {
                return new DatabaseReader(path);
            }
            catch (IOException ex)
            {
                Log.Error(ex, "Could not read GeoIP country database at {0}.", path);
                return null;
            }
            catch (InvalidDatabaseException ex)
            {
                Log.Error(ex, "GeoIP country database at {0} is invalid.", path);
                return null;
            }
        }
    }
}
