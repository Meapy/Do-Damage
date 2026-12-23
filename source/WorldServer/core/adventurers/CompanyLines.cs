using System.Collections.Generic;
using System.Linq;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// What the Lantern Company says, in balloons and in English, as all the Nexus's people speak
    /// (a new player's guide is the exception: GuideLines, which the client has in every language).
    /// Now and then something true and useful in it.
    /// </summary>
    public static class CompanyLines
    {
        // Go: off to an event together, {0} its name. Join: come to a player, at an event, in a dungeon or
        // called; Hurt: to one who's nearly dead; Event: something big has fallen
        public enum When { Idle, Greet, Kill, Event, Go, Home, Join, Boss, Thanks, Hurt }

        /// <summary>What a player's words get an answer to: a greeting or a thank you, said to nobody else.</summary>
        public static When? Answers(string text)
        {
            var words = text.ToLowerInvariant().Split(new[] { ' ', ',', '.', '!', '?', ':', ')' }, System.StringSplitOptions.RemoveEmptyEntries);
            return words.Length is 0 or > 5 ? null
                : words.Any(w => w is "thanks" or "thank" or "thx" or "ty" or "tysm" or "cheers") ? When.Thanks
                : words[0] is "hi" or "hello" or "hey" or "hiya" or "yo" or "sup" ? When.Greet : null;
        }

        private static readonly Dictionary<When, string[]>[] Lines =
        {
            // Bram, the careful one
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "One, two... no. Start again. One...", "Boots, lamp, bread, rope. Boots, lamp...", "Quiet. I like quiet. Quiet is suspicious, though.",
                    "Never sleep past the second waystone, my mother said.", "Rest beside an open waystone and you'll mend. I timed it.",
                },
                [When.Greet] = new[] { "Good. You're still in one piece. I counted.", "Mind yourself out there. I mean it.", "You're one. I'm one. That's two." },
                [When.Kill] = new[] { "One. That's one. Write that down.", "And check it twice. Yes. Dead.", "Slow and careful. See?" },
                [When.Event] = new[] { "That's one less! ...One fewer. I'll check.", "Did everyone come back? Count off!" },
                [When.Go] = new[] { "Next is {0}. Everyone here? Count off.", "Together, please. {0}, and no wandering off." },
                [When.Join] = new[] { "Right. One, two, three... and you. Good.", "Here. I counted the doors on the way." },
                [When.Boss] = new[] { "That's a big one. Stay behind something.", "One boss. Large. Noted." },
                [When.Thanks] = new[] { "You're welcome. Watch your step.", "That's what the lantern's for." },
                [When.Hurt] = new[] { "You're hurt! Nexus! NOW!", "Out! Out! I'm not counting one fewer!" },
                [When.Home] = new[] { "Home before the oil runs out. That's the rule.", "Everyone here? Right. Home." },
            },
            // Tilly
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "This is the best rock I've ever seen!", "Did you see that cloud? It was a duck!", "I named my arrows. That one was Susan.",
                    "Everything smells of adventure! And a bit of swamp.", "There are ducks on the Nexus pond that WANT to be shot at. Imagine!",
                },
                [When.Greet] = new[] { "Hello! Hello! I love your hat. Is it a hat?", "Oh, it's you! Is it you? It is now!", "You're my favourite person today!" },
                [When.Kill] = new[] { "I got it! Did anyone see? I got it!", "Sorry! Sorry. But also: yes!", "Go on, Susan!" },
                [When.Event] = new[] { "That was the best thing I've EVER seen!", "They did it! They did it! Again! Again!" },
                [When.Go] = new[] { "{0}! {0}! Can we? We're going!", "Come on, come ON! {0} won't fight itself!" },
                [When.Join] = new[] { "We're here! We're HERE! What are we doing?", "Best day EVER! Where do I shoot?" },
                [When.Boss] = new[] { "It's HUGE! Hello, huge thing!", "Everyone shoot the big one! Susan first!" },
                [When.Thanks] = new[] { "You're SO welcome!", "Any time! Every time! All the time!" },
                [When.Hurt] = new[] { "You're all red! Go to the Nexus! Go, go!", "Run! I'll distract it! Hey! HEY!" },
                [When.Home] = new[] { "Race you home! ...Nobody ever races me.", "I'm going to tell everyone about the rock." },
            },
            // Old Fenn
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "Now, was it fire, or was it frogs?", "I had a beard like this when I was nine.", "I came out here for something. It'll come to me.",
                    "In my day the gods were taller.", "Elder dungeons, my dear, have the better loot. That I do remember.",
                },
                [When.Greet] = new[] { "Ah, it's you! ...Who are you?", "Good morning. Evening? Good something.", "Have we met? Splendid either way." },
                [When.Kill] = new[] { "Fire! It WAS fire!", "I meant to do that. Mostly.", "Oh, well done, me." },
                [When.Event] = new[] { "Marvellous! What was it?", "I once beat one of those. Or it beat me. One of the two." },
                [When.Go] = new[] { "{0}, was it? Or {0}'s mother. We'll soon see.", "Off to {0}. I've brought fire. I think." },
                [When.Join] = new[] { "Ah, a dungeon. Or a pantry. We'll see.", "I'm here! ...Where is here?" },
                [When.Boss] = new[] { "Oh, I know this one. Or its uncle.", "Now THAT calls for fire." },
                [When.Thanks] = new[] { "Think nothing of it. I already have.", "Hm? Oh! Yes! Quite." },
                [When.Hurt] = new[] { "My dear, you're leaking. Nexus!", "Leave! That way! Any way!" },
                [When.Home] = new[] { "Home, I think. It's this way. Or it was.", "Time for tea. It's always time for tea." },
            },
            // Sister Oda
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "Dry socks. Nobody ever listens about dry socks.", "Your laces, dear. All of you, your laces.", "Go home before it hurts, not after.",
                    "I've patched that sleeve four times. FOUR.", "Drink something. No, not that.",
                },
                [When.Greet] = new[] { "Have you eaten? You look as if you haven't eaten.", "Let me see your boots. ...Oh, dear.", "There you are. Stand up straight." },
                [When.Kill] = new[] { "Oh, the poor thing. It did start it.", "There. Now wash your hands.", "I do wish they'd talk first." },
                [When.Event] = new[] { "Is anyone hurt? Hands up if you're hurt!", "Lovely work, dears. Now sit down." },
                [When.Go] = new[] { "{0} next, dears. Laces.", "Stay together. {0} doesn't care about your knees. I do." },
                [When.Join] = new[] { "I've brought bandages. Stand still.", "There you are. Who's hurt?" },
                [When.Boss] = new[] { "Stay close to me, dears.", "Oh, look at the size of it. Mind your toes." },
                [When.Thanks] = new[] { "Of course, dear. Now drink some water.", "Manners! Lovely." },
                [When.Hurt] = new[] { "Nexus, dear. This instant.", "You're bleeding. Home! Now!" },
                [When.Home] = new[] { "Home. Now. Wet feet, the lot of you.", "Soup's on. Come along." },
            },
            // Pip
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "I didn't take it. It was like that.", "This? Found it. Over there. Before.", "If anyone asks, I was with you.",
                    "What's in a vault stays in a vault. Even if you don't.", "Camps have the good stuff. I've only looked.",
                },
                [When.Greet] = new[] { "I've never seen you before. That's what I'll say.", "Is that your purse? Nice purse. Keep hold of it.", "Shh. Act natural." },
                [When.Kill] = new[] { "It was like that when I got here.", "Fell over. Saw the whole thing.", "Nobody saw that. Good." },
                [When.Event] = new[] { "Anyone want to check the pockets? No? I'll check the pockets.", "Ooh. That's a big one to have fallen over." },
                [When.Go] = new[] { "{0}. Never met. Let's go and not know it.", "{0} next. Dibs on the pockets." },
                [When.Join] = new[] { "Heard there were pockets.", "I was never here. Until now." },
                [When.Boss] = new[] { "Big. Slow. Full pockets.", "You keep it busy. I'll go round." },
                [When.Thanks] = new[] { "I didn't do anything. But you're welcome.", "Say it quieter." },
                [When.Hurt] = new[] { "Time to vanish. Nexus. Go.", "You look bad. Leg it!" },
                [When.Home] = new[] { "I should go. For no reason.", "Home. Before someone counts the spoons." },
            },
            // Dorrin
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "NORTH! ...That was north. We came from north.", "I'm not lost. The road is.", "WHO WANTS A FIGHT? ...Anyone? Later, then.",
                    "Bravery's mostly shouting. The rest is running.", "Ask the map for the camps, friend. I can't read it.",
                },
                [When.Greet] = new[] { "HELLO, FRIEND! Which way is the sea?", "A hero! Like me! Which way are WE going?", "HA! Look at you! Splendid!" },
                [When.Kill] = new[] { "HA! And STAY down!", "Did you hear me? I bet the sea heard me!", "THAT'S how it's done! Twice, if you miss!" },
                [When.Event] = new[] { "I SAW THAT! I'm telling EVERYONE!", "WELL FOUGHT! Which way did it fall?" },
                [When.Go] = new[] { "{0}! CHARGE! ...Which way?", "FRIENDS! {0} IS THAT WAY! OR THAT WAY!" },
                [When.Join] = new[] { "WHO CALLED FOR A HERO?", "I'M HERE! I ONLY GOT LOST TWICE!" },
                [When.Boss] = new[] { "FINALLY! SOMETHING MY SIZE!", "THAT ONE'S MINE! OURS! HIT IT!" },
                [When.Thanks] = new[] { "HA! ANY TIME, FRIEND!", "DON'T MENTION IT! MENTION IT TO EVERYONE!" },
                [When.Hurt] = new[] { "FALL BACK, FRIEND! NEXUS!", "NO SHAME IN RUNNING! RUN!" },
                [When.Home] = new[] { "Home! It's... that way. No. That way.", "I could eat a Cube God." },
            },
            // Kestrel
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "Three went by here. One was limping.", "Wind's changed.", "Too loud. All of you.",
                    "Tracks turn inland. The gods are inland.", "Old print. Yesterday's. Something big.",
                },
                [When.Greet] = new[] { "Heard you a while ago.", "Hm. Good boots.", "You step lighter than Dorrin. Everyone does." },
                [When.Kill] = new[] { "Clean.", "Done.", "It knew." },
                [When.Event] = new[] { "Big one's down. The birds stopped.", "Good hunt." },
                [When.Go] = new[] { "{0}. Fresh tracks.", "This way. {0}. Quietly." },
                [When.Join] = new[] { "Followed your tracks.", "Here. Go on." },
                [When.Boss] = new[] { "There. Don't stand still.", "Watch how it moves." },
                [When.Thanks] = new[] { "Hm.", "It's nothing." },
                [When.Hurt] = new[] { "You're done. Nexus.", "Leave. Now." },
                [When.Home] = new[] { "Dark soon.", "Going. Don't follow the river." },
            },
            // Morrow
            new Dictionary<When, string[]>
            {
                [When.Idle] = new[]
                {
                    "What a lovely spot for a grave! Not now. Someday.", "The dead are very good listeners.", "I had a skeleton once. Well, I still do.",
                    "A Necromantic Relic will wake an Elder boss, you know. They're always so surprised.", "Somebody's buried here. No? Room for somebody, then.",
                },
                [When.Greet] = new[] { "You look alive! Good for you!", "Hello! Not dead yet? No rush.", "What colour have you gone! Ah, it's the lantern." },
                [When.Kill] = new[] { "Rest well! You've earned it.", "There. Much quieter now.", "Shall I write to its family?" },
                [When.Event] = new[] { "What a funeral that'll be!", "Gone, but not for long, with me about." },
                [When.Go] = new[] { "Poor old {0}. It has no idea.", "{0}! I've picked the plot already." },
                [When.Join] = new[] { "You called? Usually they're past calling.", "A party! And nobody's even dead!" },
                [When.Boss] = new[] { "Ooh, I've a lovely spot saved for that one.", "Big coffin, that'll need." },
                [When.Thanks] = new[] { "My pleasure! No charge for the living.", "How sweet. Most of mine don't say thank you." },
                [When.Hurt] = new[] { "Not yet, not yet! Nexus!", "I've no plot ready for you! Go!" },
                [When.Home] = new[] { "Off home, before I'm late. The late Morrow! Ha.", "Goodnight, everyone. Goodnight, everyone below." },
            },
        };

        public static string[] Of(int who, When when) => Lines[who][when];

        // a line and the answer, between two of them
        private static readonly (int One, int Other, string Line, string Answer)[] Talks =
        {
            (Company.Bram, Company.Tilly, "How many lanterns have we?", "Eight! Eight beautiful lanterns!"),
            (Company.Bram, Company.Tilly, "Stay where I can see you.", "I can see you too! Hello!"),
            (Company.Tilly, Company.Bram, "Bram, look! A beetle!", "One beetle. Noted."),
            (Company.Tilly, Company.Bram, "Do you ever just run about?", "Once. I didn't care for it."),
            (Company.Fenn, Company.Oda, "Have you seen my hat?", "It's on your head, dear."),
            (Company.Fenn, Company.Oda, "What was I saying?", "That you'd put on a scarf. And you have. Good."),
            (Company.Oda, Company.Fenn, "Did you take your medicine?", "I believe I took somebody's."),
            (Company.Oda, Company.Fenn, "Sit down before you fall down.", "In that order? Very well."),
            (Company.Pip, Company.Dorrin, "You've got something on your belt. Had. You had something.", "MY SANDWICH!"),
            (Company.Pip, Company.Dorrin, "Can you be quiet? Just once?", "I AM BEING QUIET!"),
            (Company.Dorrin, Company.Pip, "PIP! WHERE ARE WE?", "Lower. Your. Voice."),
            (Company.Dorrin, Company.Pip, "Who moved the sea?", "Wasn't me. This time."),
            (Company.Kestrel, Company.Morrow, "Something died here.", "Oh, lovely! Anyone we know?"),
            (Company.Kestrel, Company.Morrow, "You hum when you walk.", "It's a funeral march. A cheerful one."),
            (Company.Morrow, Company.Kestrel, "Isn't it a beautiful night for it?", "For what?"),
            (Company.Morrow, Company.Kestrel, "What do the tracks say?", "That you stood on them."),
            (Company.Bram, Company.Pip, "I count eleven spoons. We had twelve.", "Eleven's plenty."),
            (Company.Tilly, Company.Kestrel, "What's your favourite animal? Mine's all of them!", "Quiet ones."),
            (Company.Oda, Company.Dorrin, "When did you last wash that beard?", "IT RAINED IN SPRING!"),
            (Company.Fenn, Company.Morrow, "Are you the one who does the dead?", "Somebody has to! They can't do themselves."),
        };

        public static (string Line, string Answer)[] Between(int one, int other) =>
            Talks.Where(t => t.One == one && t.Other == other).Select(t => (t.Line, t.Answer)).ToArray();
    }
}
