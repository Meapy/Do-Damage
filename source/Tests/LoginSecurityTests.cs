using System;
using System.Linq;
using Shared;
using Shared.database;
using StackExchange.Redis;
using Xunit;
using ServerType = Shared.ServerType;

namespace Tests
{
    // Sign-in tokens (Shared/database/LoginTokens.cs) and the Hello key (HelloKey.cs), on a Redis of their own.
    public class LoginSecurityTests : IClassFixture<MarketRedis>
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
        private readonly IDatabase _db;

        public LoginSecurityTests(MarketRedis redis)
        {
            redis.Conn.GetServer(redis.Conn.GetEndPoints()[0]).FlushDatabase();
            _db = redis.Db;
        }

        [Fact]
        public void ATokenSignsInUntilItIsForgotten()
        {
            var token = LoginTokens.Issue(_db, 7, Now);
            Assert.StartsWith(LoginTokens.Prefix, token);
            Assert.True(LoginTokens.LooksLikeToken(token));
            Assert.True(LoginTokens.Check(_db, 7, token, Now));
            // another account's, a changed one, a password: no
            Assert.False(LoginTokens.Check(_db, 8, token, Now));
            Assert.False(LoginTokens.Check(_db, 7, token.Substring(0, token.Length - 1) + (token[^1] == 'A' ? 'B' : 'A'), Now));
            Assert.False(LoginTokens.Check(_db, 7, "hunter22", Now));
            Assert.False(LoginTokens.Check(_db, 7, null, Now));

            // only its hash is kept
            var kept = _db.HashGetAll(LoginTokens.Key(7));
            Assert.Single(kept);
            Assert.DoesNotContain(kept, e => e.Name.ToString().Contains(token.Substring(LoginTokens.Prefix.Length)));

            var other = LoginTokens.Issue(_db, 7, Now);
            Assert.NotEqual(token, other);
            LoginTokens.Forget(_db, 7, token);
            Assert.False(LoginTokens.Check(_db, 7, token, Now));
            Assert.True(LoginTokens.Check(_db, 7, other, Now));

            // a new password ends them all
            LoginTokens.ForgetAll(_db, 7);
            Assert.False(LoginTokens.Check(_db, 7, other, Now));
            Assert.Equal(0, LoginTokens.Count(_db, 7));
        }

        [Fact]
        public void ATokenLastsWhileItIsUsed()
        {
            var token = LoginTokens.Issue(_db, 7, Now);
            Assert.True(_db.KeyTimeToLive(LoginTokens.Key(7)) > LoginTokens.Life - TimeSpan.FromMinutes(1));

            // used now and then, it goes on past its first 90 days
            Assert.True(LoginTokens.Check(_db, 7, token, Now.AddDays(80)));
            Assert.True(LoginTokens.Check(_db, 7, token, Now.AddDays(160)));

            // unused for longer than that, it's gone
            var idle = LoginTokens.Issue(_db, 7, Now);
            Assert.False(LoginTokens.Check(_db, 7, idle, Now.AddDays(91)));
            Assert.False(LoginTokens.Check(_db, 7, idle, Now));
        }

        [Fact]
        public void AnAccountKeepsItsMostRecentlyUsedTokens()
        {
            var tokens = Enumerable.Range(0, LoginTokens.MaxPerAccount + 3)
                .Select(i => LoginTokens.Issue(_db, 7, Now.AddMinutes(i)))
                .ToList();
            Assert.Equal(LoginTokens.MaxPerAccount, LoginTokens.Count(_db, 7));
            Assert.All(tokens.Take(3), t => Assert.False(LoginTokens.Check(_db, 7, t, Now.AddHours(1))));
            Assert.All(tokens.Skip(3), t => Assert.True(LoginTokens.Check(_db, 7, t, Now.AddHours(1))));
        }

        [Fact]
        public void TheHelloKeyIsHandedOutOnceEveryWorldServerOpensIt()
        {
            ServerInfo World(bool opens) => new ServerInfo { type = ServerType.World, helloKey = opens };
            var account = new ServerInfo { type = ServerType.Account };
            // an older world server says nothing of it (a rolling deploy's old slot)
            var older = Newtonsoft.Json.JsonConvert.DeserializeObject<ServerInfo>("{\"name\":\"Europe 2\",\"type\":1,\"playerList\":[]}");
            Assert.False(older.helloKey);
            var newer = Newtonsoft.Json.JsonConvert.DeserializeObject<ServerInfo>(Newtonsoft.Json.JsonConvert.SerializeObject(World(true)));
            Assert.True(newer.helloKey);

            Assert.True(HelloKey.EveryServerOpens(new[] { account, World(true), newer }));
            Assert.False(HelloKey.EveryServerOpens(new[] { account, World(true), older }));
            Assert.False(HelloKey.EveryServerOpens(new[] { account }));
            Assert.False(HelloKey.EveryServerOpens(new ServerInfo[0]));
        }

        [Fact]
        public void TheHelloKeyIsMadeOnceAndOpensWhatIsSealedForIt()
        {
            var key = HelloKey.Load(_db);
            var again = HelloKey.Load(_db);
            Assert.Equal(key.PublicKey, again.PublicKey);
            Assert.Contains("PRIVATE KEY", (string)_db.StringGet(HelloKey.RedisKey));

            var sealedGuid = HelloKey.Seal(key.PublicKey, "someone@example.com");
            Assert.True(HelloKey.IsSealed(sealedGuid));
            Assert.Equal("someone@example.com", key.Open(sealedGuid));
            Assert.Equal("someone@example.com", again.Open(sealedGuid));
            // sealed twice, it reads differently (OAEP is randomised)
            Assert.NotEqual(sealedGuid, HelloKey.Seal(key.PublicKey, "someone@example.com"));

            // a legacy field isn't this key's; garbage and another key's don't open
            Assert.False(HelloKey.IsSealed("U29tZXRoaW5n"));
            Assert.Null(key.Open("U29tZXRoaW5n"));
            Assert.Null(key.Open(HelloKey.Mark + "not base64!"));
            Assert.Null(key.Open(HelloKey.Mark + Convert.ToBase64String(new byte[256])));
            _db.KeyDelete(HelloKey.RedisKey);
            var other = HelloKey.Load(_db);
            Assert.NotEqual(key.PublicKey, other.PublicKey);
            Assert.Null(other.Open(sealedGuid));
        }
    }
}
