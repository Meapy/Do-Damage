using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Shared.resources
{
    // Tokens that come as one item per count ("Mystery ST Shard x1" to "Mystery ST Shard x15", "Heart x 1"
    // to "Heart x 10"): each has a <Quantity> matching the number in its id. Dropping one such item onto
    // another of its kind joins them into the item of their sum, up to the kind's biggest; what's over
    // that stays where the dropped one was (InvSwapHandler). Items that count down as they're used
    // (a <SuccessorId>: the Heroic Undead Lair Unlockers, the Snowballs) aren't joined.
    public sealed class TokenStacks
    {
        private static readonly Regex CountedId = new Regex(@"^(.*?)\s*x\s*(\d+)$", RegexOptions.Compiled);

        // each kind's items by count, keyed by the id without its count
        private readonly Dictionary<string, Dictionary<int, Item>> _kinds = new Dictionary<string, Dictionary<int, Item>>();
        private readonly Dictionary<ushort, (string Kind, int Count)> _items = new Dictionary<ushort, (string, int)>();

        private static XmlData _builtFor;
        private static TokenStacks _built;

        public static TokenStacks Of(XmlData data)
        {
            var built = _built;
            if (built != null && ReferenceEquals(_builtFor, data))
                return built;
            built = new TokenStacks(data.Items.Values);
            _builtFor = data;
            _built = built;
            return built;
        }

        public TokenStacks(IEnumerable<Item> items)
        {
            foreach (var item in items)
            {
                if (item.Quantity <= 0 || item.SuccessorId != null)
                    continue;
                var m = CountedId.Match(item.ObjectId);
                if (!m.Success || !int.TryParse(m.Groups[2].Value, out var n) || n != item.Quantity)
                    continue;
                var kind = m.Groups[1].Value;
                if (!_kinds.TryGetValue(kind, out var counts))
                    _kinds[kind] = counts = new Dictionary<int, Item>();
                counts[n] = item;
            }
            foreach (var kind in _kinds.Where(k => k.Value.Count < 2).Select(k => k.Key).ToList())
                _kinds.Remove(kind);
            foreach (var (kind, counts) in _kinds)
                foreach (var (n, item) in counts)
                    _items[item.ObjectType] = (kind, n);
        }

        // the kind's biggest count, or 0 for an item that isn't one
        public int Most(Item item) =>
            item != null && _items.TryGetValue(item.ObjectType, out var it) ? _kinds[it.Kind].Keys.Max() : 0;

        public bool IsToken(Item item) => item != null && _items.ContainsKey(item.ObjectType);

        // Joins `dropped` into `onto`: true with what each becomes (`rest` null when nothing is left
        // over), false when they aren't of one kind, `onto` is already full, or an item of the counts
        // needed doesn't exist (then they swap as before).
        public bool Join(Item onto, Item dropped, out Item joined, out Item rest)
        {
            joined = rest = null;
            if (onto == null || dropped == null)
                return false;
            if (!_items.TryGetValue(onto.ObjectType, out var a) || !_items.TryGetValue(dropped.ObjectType, out var b) || a.Kind != b.Kind)
                return false;
            var counts = _kinds[a.Kind];
            var most = counts.Keys.Max();
            if (a.Count >= most)
                return false;
            var sum = a.Count + b.Count;
            var left = Math.Max(0, sum - most);
            if (!counts.TryGetValue(sum - left, out var j))
                return false;
            Item r = null;
            if (left > 0 && !counts.TryGetValue(left, out r))
                return false;
            joined = j;
            rest = r;
            return true;
        }
    }
}
