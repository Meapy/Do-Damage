using StackExchange.Redis;
using System;
using System.Security.Cryptography;
using System.Text;

namespace Shared.database
{
    /// <summary>
    /// The key a client seals Hello's account name and password with, for the world server alone
    /// to open. It is made once (RSA 2048) and kept in Redis (helloKey, the private key in PEM),
    /// never in the repository, and every server on that Redis uses it: the world servers open
    /// Hellos with it, the account server gives its public half to clients in /char/list
    /// (&lt;HelloKey&gt;, base64 DER SubjectPublicKeyInfo), over HTTPS for published clients. A
    /// field sealed with it is <see cref="Mark"/> and the base64 of RSA-OAEP with SHA-256.
    ///
    /// Older clients seal with the legacy key built into them (WorldServer's RSA.cs), whose private
    /// half has long been public; the world server still opens those. Don't delete helloKey while
    /// servers run: each keeps the key it read, and clients the public half they were given.
    /// </summary>
    public sealed class HelloKey
    {
        public const string RedisKey = "helloKey";
        public const string Mark = "k2:";

        private readonly RSA _rsa;
        private readonly object _lock = new object();

        /// <summary>The public half, as /char/list gives it.</summary>
        public string PublicKey { get; }

        private HelloKey(string pem)
        {
            _rsa = RSA.Create();
            _rsa.ImportFromPem(pem);
            PublicKey = Convert.ToBase64String(_rsa.ExportSubjectPublicKeyInfo());
        }

        /// <summary>The key in this Redis, made and stored first if there is none (the first server to start makes it).</summary>
        public static HelloKey Load(IDatabase db)
        {
            var pem = (string)db.StringGet(RedisKey);
            if (pem == null)
            {
                using var made = RSA.Create(2048);
                db.StringSet(RedisKey, made.ExportPkcs8PrivateKeyPem(), when: When.NotExists);
                pem = db.StringGet(RedisKey);
            }
            return new HelloKey(pem);
        }

        /// <summary>
        /// Whether clients may be given the key: only once every world server running opens Hellos
        /// sealed with it (ServerInfo.helloKey). Until an older one has gone (a rolling deploy's
        /// old slot, the testing server on an older build), clients keep the legacy key, which
        /// every server opens.
        /// </summary>
        public static bool EveryServerOpens(System.Collections.Generic.IEnumerable<ServerInfo> servers)
        {
            var any = false;
            foreach (var s in servers)
            {
                if (s.type != ServerType.World)
                    continue;
                if (!s.helloKey)
                    return false;
                any = true;
            }
            return any;
        }

        /// <summary>Whether a Hello field was sealed with this key (else with the legacy one).</summary>
        public static bool IsSealed(string field) => field != null && field.StartsWith(Mark, StringComparison.Ordinal);

        /// <summary>A sealed field's text; null if it won't open.</summary>
        public string Open(string field)
        {
            if (!IsSealed(field))
                return null;
            try
            {
                var data = Convert.FromBase64String(field.Substring(Mark.Length));
                byte[] text;
                lock (_lock)
                    text = _rsa.Decrypt(data, RSAEncryptionPadding.OaepSHA256);
                return Encoding.UTF8.GetString(text);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        /// <summary>Seals a field as a client does (tests).</summary>
        public static string Seal(string publicKey, string text)
        {
            using var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return Mark + Convert.ToBase64String(rsa.Encrypt(Encoding.UTF8.GetBytes(text), RSAEncryptionPadding.OaepSHA256));
        }
    }
}
