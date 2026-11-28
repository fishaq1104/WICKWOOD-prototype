// Wickwood - prototype conversations: every character introduces themselves ("Hi, I'm Bramble...") and says what
// they do. The full Glow One story dialogue will replace these later, so they are kept short and simple.
// Each id (set on a WWTalk) returns the right lines; meeting someone sets the flag "Met_<id>" (the guide trail,
// the journal and Friends of Wickwood use it) and the older story flags the case board still counts.
using static Wickwood.WWConv;

namespace Wickwood
{
    public static class WWGlowOne
    {
        const string W = "Wick", M = "The Mender", B = "Bramble", F = "Fen", P = "Pip", R = "Rook", S = "Big Sun";
        const string G1 = "Concerned Gardener", G2 = "Bee Supporter", N1 = "Worried Neighbour", N2 = "Path Helper";
        static bool Has(string f) => WWStory.Has(f);
        static System.Action Set(params string[] f) => () => { foreach (var x in f) WWStory.Set(x); };

        /// The flag set the first time the Mender meets someone (e.g. "Met_bramble").
        public static string MetFlag(string id) => "Met_" + id;
        public static bool HasMet(string id) => Has(MetFlag(id));

        /// Everyone the guide introduces, in order (the Mender's first walk round Threadwell Green).
        public static readonly string[] Tour = { "bigsun", "bramble", "fen", "pip", "rook", "bee", "mud" };
        public const string MetEveryone = "MetEveryone";

        public static WWConv Get(string id)
        {
            switch (id)
            {
                case "wick_wake": return WickWake();
                case "wick_arrive": return WickArrive();
                case "bigsun": return BigSun();
                case "bramble": return Bramble();
                case "fen": return Fen();
                case "pip": return Pip();
                case "rook": return Rook();
                case "bee": return Bee();
                case "mud": return Mud();
                case "clue_checklist": return Look("It's the garden checklist. Big Sun needs watering every day!", "CLUE_CHECKLIST");
                case "clue_can": return Look("Here's the watering can that the gardeners use for Big Sun.", "CLUE_WATERING_CAN");
                case "clue_tracks": return Look("Little tracks lead toward the compost heap.", "CLUE_COMPOST_TRACKS");
                case "clue_shed": return Look("Footprints lead toward Bramble's shed.", "CLUE_SHED_FOOTPRINTS");
            }
            return null;
        }

        /// Marks someone as met (and finishes the tour once everyone has been met).
        static System.Action Meet(string id, params string[] more) => () =>
        {
            foreach (var x in more) WWStory.Set(x);
            WWStory.Set(MetFlag(id));
            bool all = true; foreach (var t in Tour) if (!HasMet(t)) all = false;
            if (all) WWStory.Set(MetEveryone);
        };

        // ---- the very start: Wick is asleep on the table at the Mender's home (WWHomeIntro)
        static WWConv WickWake() => new WWConv()
            .Do(WWHomeIntro.WickWakesUp) // Wick lifts off the table and flies up to say hello
            .Say(W, "Mmm... zzz... huh? Oh! Oh hiiii!")
            .Say(M, "Good morning! Who are you?")
            .Say(W, "I'm Wick, your lantern guide! Wherever we go in Wickwood, I'll light the way.")
            .Say(W, "There are lots of friends to meet in Threadwell Green. Follow my golden light and we'll meet everyone, one by one!")
            .Do(Set(WWHomeIntro.WickJoined));

        // ---- the start after the opening cinematic (WWOpening): Wick explains the golden trail
        static WWConv WickArrive() => new WWConv()
            .Say(W, "Hello, Mender! I'm Wick, a little lantern from the Lantern Tree.")
            .Say(W, "When the golden threads snapped, my light was the only one left... so I flew to find you!")
            .Say(M, "Me? But what can I do?")
            .Say(W, "You're a Mender! With that golden needle, you can help friends understand each other again and mend every broken thread.")
            .Say(W, "And I'll be your guide. Follow my golden light and I'll take you to meet everyone in Threadwell Green, one by one.")
            .Say(W, "Let's start with Big Sun, the heart of our garden!")
            .Do(Set(WWHomeIntro.WickJoined));

        static WWConv Look(string line, string flag) => new WWConv().Say(W, line).Do(Set(flag));

        // ---- characters: who they are and what they do
        static WWConv BigSun()
        {
            if (HasMet("bigsun")) return new WWConv().Say(S, "Hello again, little Mender! I'm soaking up the sunshine.");
            return new WWConv()
                .Say(S, "Hello, little Mender! I'm Big Sun, the biggest flower in Threadwell Green.")
                .Say(S, "I love warm sunshine and a big drink of water. Everyone in the village looks after me!")
                .Say(W, "Big Sun is the heart of the garden. Now let's meet the friends who live here!")
                .Do(Meet("bigsun", "ArrivedThreadwell"));
        }

        static WWConv Bramble()
        {
            if (HasMet("bramble")) return new WWConv().Say(B, "Hello again! The seeds are all sorted for today.");
            return new WWConv()
                .Say(B, "Oh! Hello there. I'm Bramble.")
                .Say(B, "I'm the gardener of Threadwell Green. I look after the shed, the seeds and all the flower beds.")
                .Say(M, "Nice to meet you, Bramble!")
                .Do(Meet("bramble", "BrambleConversationComplete"));
        }

        static WWConv Fen()
        {
            if (HasMet("fen")) return new WWConv().Say(F, "Hello again! The grove is looking lovely today.");
            return new WWConv()
                .Say(F, "Hello! I'm Fen.")
                .Say(F, "I'm the keeper of the grove. I make sure every tree and flower is happy, especially Big Sun!")
                .Say(M, "That sounds like a very important job!")
                .Do(Meet("fen", "FenConversationComplete"));
        }

        static WWConv Pip()
        {
            if (HasMet("pip")) return new WWConv().Say(P, "Hi again! I just spotted a ladybird on that leaf!");
            return new WWConv()
                .Say(P, "Oh! Hi! I'm Pip, a little moss sprite.")
                .Say(P, "I notice all the tiny things: ladybirds, footprints, even a snapped thread!")
                .Say(W, "If anything is ever lost, Pip is the best friend to ask.")
                .Do(Meet("pip", "PipConversationComplete"));
        }

        static WWConv Rook()
        {
            if (HasMet("rook")) return new WWConv().Say(R, "Hello again. The compost is coming along nicely.");
            return new WWConv()
                .Say(R, "Hello. I'm Rook.")
                .Say(R, "I look after the compost heap. Old leaves and peels turn into rich soil for the whole garden.")
                .Say(M, "So you help everything grow!")
                .Do(Meet("rook", "RookConversationComplete"));
        }

        // ---- woodland residents: the beehive neighbours and the muddy path
        static WWConv Bee()
        {
            if (HasMet("bee")) return new WWConv().Say(G2, "The bees say hello! Bzzz!");
            return new WWConv()
                .Say(G1, "Hello! I'm a gardener. I grow the prettiest flowers here by the beehive.")
                .Say(G2, "And I'm the Bee Supporter! I look after the bees, and they help every flower grow.")
                .Say(G1, "We don't always agree about where the hive should go...")
                .Say(W, "Maybe we can help them find a spot that's good for bees and flowers!")
                .Do(Meet("bee", "BeeDisputeComplete"));
        }

        static WWConv Mud()
        {
            if (HasMet("mud")) return new WWConv().Say(N2, "Mind the mud! We're keeping an eye on it.");
            return new WWConv()
                .Say(N1, "Hello! I walk along this path every morning.")
                .Say(N2, "And I'm the Path Helper. I'm always the first to grab a shovel when something needs fixing!")
                .Say(N1, "The rain has made the path very muddy again.")
                .Say(W, "Let's remember this spot. Our friends might need a helping hand here!")
                .Do(Meet("mud", "MuddyPathComplete"));
        }
    }
}
