using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;

namespace WorldServer.core.worlds
{
    /// <summary>
    /// What Oryx has to say about each of the realm's events: as it comes, now and then while it
    /// stands, and once it falls, where {KILLER} is whoever landed the last hit. In his own words; by
    /// the event's id (RealmManager.EventParts).
    /// </summary>
    public static class OryxLines
    {
        public sealed class Lines
        {
            public string[] Comes = Array.Empty<string>();
            public string[] Stands = Array.Empty<string>();
            public string[] Falls = Array.Empty<string>();
        }

        private static Lines Of(string[] comes, string[] stands, string[] falls) => new Lines { Comes = comes, Stands = stands, Falls = falls };

        public static readonly Dictionary<string, Lines> All = new Dictionary<string, Lines>
        {
            ["Lucky Djinn"] = Of(
                new[] { "A Lucky Djinn? In MY realm? Nobody here is allowed luck but me!" },
                new[] { "Make your wish, mortals. I already know how it ends.", "That Djinn grants wishes. Mine was for you to lose." },
                new[] { "Your luck will run out, {KILLER}. Mine never does." }),
            ["Lucky Ent God"] = Of(
                new[] { "My Lucky Ent God has put down roots. Try not to become its mulch." },
                new[] { "Four leaves on its clover, and not one of them for you!", "Go on, hug the tree." },
                new[] { "You chopped it DOWN? {KILLER}, do you know how long those take to grow?" }),
            ["Dragon Head"] = Of(
                Array.Empty<string>(),
                new[]
                {
                    "My Rock Dragon will end your pathetic existence!",
                    "Fools, no one can withstand the power of my Rock Dragon!",
                    "The Rock Dragon will guard his post until the bitter end.",
                    "The Rock Dragon will never let you enter the Lair of Draconis.",
                },
                new[] { "Rubble! You've turned my dragon into RUBBLE, {KILLER}!", "That lair was shut for your sake, not mine. You'll see." }),
            ["EH Event Hive"] = Of(
                new[] { "Do you hear that buzzing? That's the sound of you losing." },
                new[] { "Three guards for one nest. I spoil those bees.", "Run if you like. They fly faster." },
                new[] { "The whole nest? Who is going to make my honey NOW?" }),
            ["Garnet Statue"] = Of(
                new[] { "Two statues, one red, one green, and neither likes visitors." },
                new[] { "Garnet and Jade have stood for a thousand years. You won't last a minute.", "Hit one, and the other takes it personally." },
                new[] { "Those were ANTIQUES, {KILLER}!" }),
            ["Skull Shrine"] = Of(
                new[] { "A Skull Shrine rises! There's always room on it for one more." },
                new[] { "My Skull Shrine burns day and night. Come and be the kindling!", "Every skull on that shrine once thought it was a hero." },
                new[] { "You've put out my shrine, {KILLER}. I shall light the next one with YOU." }),
            ["Cube God"] = Of(
                new[] { "Behold my Cube God! Perfect on every side, which is more than I can say for you." },
                new[] { "You cannot outwit a Cube God. It has six faces and you barely have one!", "My Cube God has you cornered. It has plenty of corners." },
                new[] { "{KILLER}, you square! That was my favourite cube!", "So you can break a box. Well done." }),
            ["Pentaract"] = Of(
                new[] { "Five towers, five thousand eyes. My Pentaract sees you coming." },
                new[] { "Leave one tower standing and the rest rise again. Can you count to five?", "It's rude to stare. My Pentaract doesn't care." },
                new[] { "You've blinded my Pentaract! Now who will watch you suffer?" }),
            ["Grand Sphinx"] = Of(
                new[] { "My Grand Sphinx has a riddle for you. The answer is your doom." },
                new[] { "The Grand Sphinx has buried better heroes than you under softer sand.", "Guess wrongly. I dare you." },
                new[] { "What has two legs and won't live to see tomorrow? YOU, {KILLER}!" }),
            ["Lord of the Lost Lands"] = Of(
                new[] { "The Lord of the Lost Lands returns! He lost his lands. He won't lose to you." },
                new[] { "Break his crystals if you can. He has had centuries to practise.", "He was a king before I was a god. Show some respect, and die." },
                new[] { "The lost lands have lost their lord. How careless of them." }),
            ["Hermit God"] = Of(
                new[] { "My Hermit God has come out of his shell. You should be flattered, and afraid." },
                new[] { "He only ever wanted to be left alone. You had to go and poke him.", "My Hermit God will drag you down where the sun never comes!" },
                new[] { "Without my Hermit God the seas belong to nobody, {KILLER}. You'll wish they were still his." }),
            ["Ghost Ship"] = Of(
                new[] { "A sail with no wind, a crew with no pulse. My Ghost Ship has come for you!" },
                new[] { "There's always a hammock free on the Ghost Ship.", "You cannot drown the drowned!" },
                new[] { "You SANK it? It was already sunk once, {KILLER}!" }),
            ["shtrs Defense System"] = Of(
                new[] { "The Forgotten King has sent his Avatar? Even I leave that one alone." },
                new[] { "Strike the Avatar down, and you'll wake what it stands for. Think about that.", "The Shatters were sealed for a reason, fools!" },
                new[] { "You've opened the way to the Shatters. Even I would not go in there, {KILLER}." }),
            ["Gilded Thief"] = Of(
                new[] { "Is that MY gold? THIEF! Somebody catch it, and then give it BACK!" },
                new[] { "Why is nobody catching that thief? Must I do everything myself?", "Every coin in that sack has my face on it!" },
                new[] { "At last! Now hand over my gold. {KILLER}? Where are you going with that?" }),
            ["Starborn Colossus"] = Of(
                new[] { "The sky itself sends me soldiers! Look up, mortals. Too late!" },
                new[] { "While its moons turn, your blades are feathers.", "You're fighting a STAR. Have you thought this through?" },
                new[] { "It fell from the heavens only to fall to {KILLER}. What a waste of a star." }),
            ["Blight Mother"] = Of(
                new[] { "Even I don't care for the smell, but my Blight Mother does good work." },
                new[] { "Leave her pods alone. I'd love to see what comes out.", "She'll have the whole realm in bloom by morning. Grey bloom." },
                new[] { "Weeding, are we, {KILLER}? She'll grow back. They always do." }),
            ["Rime Herald"] = Of(
                new[] { "The Rime Herald walks, and the Ice Tomb stirs behind him. Dress warmly. It won't help." },
                new[] { "His dead don't feel the cold. You will.", "Stand still a moment longer and you'll stand still for ever." },
                new[] { "{KILLER} has broken the Herald, and opened a tomb that was shut for good reason!" }),
            ["Plague Doctor"] = Of(
                new[] { "My physician is holding a surgery today. No appointments. No survivors, either." },
                new[] { "He says you'll feel better soon. He's never once been right.", "Don't spill his medicine. It's the only batch that might work!" },
                new[] { "You've struck off my doctor, {KILLER}! Who will look at my BACK?" }),
            ["Possessed Pumpkin"] = Of(
                new[] { "I only carved it a face. It was the pumpkin's idea to use it." },
                new[] { "Mind the little ones. They haven't been fed.", "When it shuts its eyes, that isn't a nap." },
                new[] { "{KILLER} has smashed my pumpkin! Fine. Soup. There will be SOUP." }),
            ["Ancient Kaiju"] = Of(
                new[] { "That rumbling? Either my stomach, or something older than this realm. Run. It's the second one." },
                new[] { "When its back glows, I would suggest being somewhere else.", "It was asleep for ten thousand years. And you WOKE it?" },
                new[] { "It outlived the mountains, and {KILLER} happened to it. I almost feel sorry for the thing." }),
        };

        // Realm 2's hunting, and the realm's end drawing near
        public static readonly string[] Hunted =
        {
            "Stop killing my beasts! Do you know what I spend on FEED?",
            "My camps, my gods, my good monsters... you're picking my realm apart!",
            "Every beast you slay, I FEEL it. It itches.",
        };

        /// <summary>One of the lines, filled in; null when there are none, or only some that name a killer nobody is.</summary>
        public static string Pick(string[] lines, string killer, Random random)
        {
            var fit = lines.Where(l => killer != null || !l.Contains("{KILLER}")).ToArray();
            return fit.Length == 0 ? null : fit[random.Next(fit.Length)].Replace("{KILLER}", killer ?? "");
        }
    }

    public sealed partial class RealmManager
    {
        private const int OryxEveryMs = 75000;          // between his remarks on the events still standing
        private const int OryxAfterMs = 2500;           // after the news, when one comes or falls
        private long _lastTaunt;

        private void OryxOn(string evt, Func<OryxLines.Lines, string[]> which, string killer = null)
        {
            if (!OryxLines.All.TryGetValue(evt, out var lines) || OryxLines.Pick(which(lines), killer, Random.Shared) is not string line)
                return;
            _lastTaunt = _now;
            World.StartNewTimer(OryxAfterMs, (w, t) =>
            {
                if (!World.Closed)
                    BroadcastMsg(line);
            });
        }

        // every 20 s: now and then, a word on one of the events still standing
        private void HandleAnnouncements()
        {
            if (World.Closed || _now - _lastTaunt < OryxEveryMs)
                return;
            var standing = _parts.Where(p => p.Counted && !p.Static && !p.Enemy.Dead && p.Enemy.World == World).Select(p => p.Event).Distinct().ToList();
            if (standing.Count == 0 || !OryxLines.All.TryGetValue(standing[Random.Shared.Next(standing.Count)], out var lines))
                return;
            if (OryxLines.Pick(lines.Stands, null, Random.Shared) is string line)
            {
                _lastTaunt = _now;
                BroadcastMsg(line);
            }
        }
    }
}
