// Wickwood - the authored journal content: character roster and memory definitions (data only, no UI).
// WWJournalBuild turns these into assets ONCE: Assets/_Wickwood/Data/Memories/MEM_*.asset.
// After that, edit the assets in the Inspector; re-running the builder never overwrites an existing memory asset.
using System.Collections.Generic;
using Wickwood;

namespace Wickwood.EditorTools
{
    public static class WWJournalContent
    {
        public struct Person { public string id, prefab, name, bio; }
        public static readonly Person[] People =
        {
            new Person { id = "mender",    prefab = "Hero_Placeholder", name = "The Mender",        bio = "That's me! I listen, look for clues and help people understand each other." },
            new Person { id = "wick",      prefab = "Wick",             name = "Wick",              bio = "A talking lantern, my guide and companion." },
            new Person { id = "bramble",   prefab = "Bramble",          name = "Bramble",           bio = "A gentle hedgehog gardener who looks after the shed and the seeds." },
            new Person { id = "fen",       prefab = "Fen",              name = "Fen",               bio = "Keeper of the grove. Cares deeply about Big Sun." },
            new Person { id = "pip",       prefab = "Pip",              name = "Pip",               bio = "A curious moss sprite who notices the little things." },
            new Person { id = "rook",      prefab = "Rook",             name = "Rook",              bio = "A watchful sprite who tends the compost heap." },
            new Person { id = "gardener",  prefab = "Res_Gardener",     name = "Concerned Gardener",bio = "Grows the prettiest flowers near the beehive." },
            new Person { id = "beefriend", prefab = "Res_BeeGold",      name = "Bee Supporter",     bio = "Loves the bees and everything they do for the garden." },
            new Person { id = "neighbour", prefab = "Res_PathPlum",     name = "Worried Neighbour", bio = "Walks the muddy path every morning." },
            new Person { id = "pathhelper",prefab = "Res_BeeBlue",      name = "Path Helper",       bio = "Always first to grab a shovel when something needs fixing." },
        };

        public class Def
        {
            public string id, title, chapter, location, description, choice, outcome, snapshot, trigger;
            public WWMemoryCategory category; public bool useChoice, sample;
            public (string who, string role)[] cast;
        }

        const string G1 = "Glow One • Threadwell Green", KITE = "Side Story • The Kite Meadow";

        public static readonly List<Def> Memories = new List<Def>
        {
            // ---------------- sample memories (seeded into an empty journal; switch off on the database for release)
            new Def { id = "MEM_S1_NewFriend", sample = true, category = WWMemoryCategory.Encounter, chapter = KITE, location = "Pip's Treehouse", snapshot = "Snap_KiteFriend",
                title = "A New Friend",
                description = "Near the treehouse I met Pip, a moss sprite who notices tiny things: a ladybird on a leaf, a snapped thread, a footprint in the dew.",
                choice = "I said hello and asked what Pip was looking at.",
                outcome = "Pip showed me a trail of torn kite string blowing across the meadow.",
                cast = new[] { ("pip", "Showed me the torn string."), ("wick", "Said hello in a very bright voice.") } },
            new Def { id = "MEM_S2_Helping", sample = true, category = WWMemoryCategory.Story, chapter = KITE, location = "The Beehive Garden", snapshot = "Snap_KiteHelp",
                title = "A Helping Hand",
                description = "The Concerned Gardener was carrying heavy flowerpots past the beehive and looked very tired.",
                choice = "I'll carry the pots with you!",
                outcome = "We moved every pot together. She gave me a strip of bright felt \"for something important\".",
                cast = new[] { ("gardener", "Needed help with the flowerpots."), ("wick", "Lit the way between the flower beds.") } },
            new Def { id = "MEM_S3_BrokenKite", sample = true, category = WWMemoryCategory.Discovery, chapter = KITE, location = "The Kite Meadow", snapshot = "Snap_KiteBroken",
                title = "The Broken Kite",
                description = "I discovered that the village's special kite was damaged. It had a big tear and its tail was snapped. The residents were worried…",
                outcome = "Wick reminded me to find out what happened before deciding anything.",
                cast = new[] { ("wick", "Helped discover the problem."), ("pip", "Was worried about the kite.") } },
            new Def { id = "MEM_S4_MendKite", sample = true, category = WWMemoryCategory.Choice, chapter = KITE, location = "The Kite Meadow", snapshot = "Snap_KiteMend",
                title = "Mending the Kite",
                description = "Pip wondered if the kite could ever fly again. Everyone was looking at me.",
                choice = "I'll help fix the kite!",
                outcome = "The residents agreed to work together and find the missing materials.",
                cast = new[] { ("pip", "Found new string."), ("fen", "Stitched the tear with green wool."), ("wick", "Held the light steady.") } },
            new Def { id = "MEM_S5_KiteFlies", sample = true, category = WWMemoryCategory.Milestone, chapter = KITE, location = "The Kite Meadow", snapshot = "Snap_KiteFly",
                title = "Up, Up and Away!",
                description = "With its new patch and a brand-new tail, the kite caught the wind and climbed above the trees.",
                choice = "Let's all hold the string together!",
                outcome = "Everyone cheered. The kite is flying again, and the meadow feels happy.",
                cast = new[] { ("pip", "Held the string first."), ("fen", "Ran with the kite."), ("wick", "Glowed extra bright.") } },

            // ---------------- Glow One prototype: recorded when the Mender meets someone (WWGlowOne introductions)
            new Def { id = "MEM_G1_FenConcern", trigger = "WickJoined", category = WWMemoryCategory.Milestone, chapter = G1, location = "The Mender's Home", snapshot = "",
                title = "Wick Wakes Up",
                description = "Wick was fast asleep on the table. When I woke him, he flew up and said hello!",
                outcome = "Wick is my lantern guide. He lights the way wherever we go.",
                cast = new[] { ("wick", "My lantern guide.") } },
            new Def { id = "MEM_G1_Arrive", trigger = "Met_bigsun", category = WWMemoryCategory.Encounter, chapter = G1, location = "Threadwell Green", snapshot = "Snap_BigSun",
                title = "Meeting Big Sun",
                description = "Big Sun is the biggest flower in Threadwell Green. It loves warm sunshine and a big drink of water.",
                outcome = "Wick said Big Sun is the heart of the garden.",
                cast = new[] { ("wick", "Showed me Big Sun.") } },
            new Def { id = "MEM_G1_Bramble", trigger = "Met_bramble", category = WWMemoryCategory.Encounter, chapter = G1, location = "Threadwell Green", snapshot = "Snap_Bramble",
                title = "Meeting Bramble",
                description = "Bramble is the gardener of Threadwell Green. He looks after the shed, the seeds and all the flower beds.",
                outcome = "Now I know who to ask about the garden!",
                cast = new[] { ("bramble", "The gardener.") } },
            new Def { id = "MEM_G1_FenQuestion", trigger = "Met_fen", category = WWMemoryCategory.Encounter, chapter = G1, location = "Threadwell Green", snapshot = "Snap_Fen",
                title = "Meeting Fen",
                description = "Fen is the keeper of the grove. He makes sure every tree and flower is happy, especially Big Sun!",
                outcome = "Fen has a very important job.",
                cast = new[] { ("fen", "Keeper of the grove.") } },
            new Def { id = "MEM_G1_Pip", trigger = "Met_pip", category = WWMemoryCategory.Encounter, chapter = G1, location = "Threadwell Green", snapshot = "Snap_Pip",
                title = "Meeting Pip",
                description = "Pip is a little moss sprite who notices all the tiny things: ladybirds, footprints, even a snapped thread!",
                outcome = "If anything is ever lost, Pip is the friend to ask.",
                cast = new[] { ("pip", "A moss sprite.") } },
            new Def { id = "MEM_G1_Rook", trigger = "Met_rook", category = WWMemoryCategory.Encounter, chapter = G1, location = "The Compost Heap", snapshot = "Snap_Rook",
                title = "Meeting Rook",
                description = "Rook looks after the compost heap, turning old leaves and peels into rich soil for the whole garden.",
                outcome = "Rook helps everything grow!",
                cast = new[] { ("rook", "Keeper of the compost heap.") } },
            new Def { id = "MEM_G1_Bees", trigger = "Met_bee", category = WWMemoryCategory.Encounter, chapter = G1, location = "The Beehive", snapshot = "Snap_Bees",
                title = "The Beehive Neighbours",
                description = "By the beehive I met a gardener who grows the prettiest flowers and the Bee Supporter, who looks after the bees. They don't always agree about where the hive should go.",
                outcome = "Maybe we can help them find a spot that's good for bees and flowers!",
                cast = new[] { ("gardener", "Grows the flowers by the hive."), ("beefriend", "Looks after the bees.") } },
            new Def { id = "MEM_G1_Mud", trigger = "Met_mud", category = WWMemoryCategory.Encounter, chapter = G1, location = "The Muddy Path", snapshot = "Snap_Mud",
                title = "The Muddy Path",
                description = "A neighbour who walks this path every morning and the Path Helper told me the rain has made it very muddy.",
                outcome = "Our friends might need a helping hand here!",
                cast = new[] { ("neighbour", "Walks the path every morning."), ("pathhelper", "Always first to grab a shovel.") } },
            new Def { id = "MEM_G1_BrambleExplains", trigger = "MetEveryone", category = WWMemoryCategory.Milestone, chapter = G1, location = "Threadwell Green", snapshot = "Snap_Gathering",
                title = "Friends Everywhere!",
                description = "I met every friend in Threadwell Green, one by one, with Wick lighting the way.",
                outcome = "Now I can explore wherever I like!",
                cast = new[] { ("wick", "Lit the way.") } },
            // little discoveries (the clue spots around the green)
            new Def { id = "MEM_G1_Checklist", trigger = "CLUE_CHECKLIST", category = WWMemoryCategory.Discovery, chapter = G1, location = "The Garden Checklist", snapshot = "Snap_Checklist",
                title = "The Garden Checklist",
                description = "The checklist by the bench says Big Sun needs watering every day.",
                outcome = "Now I know how to look after Big Sun!",
                cast = new[] { ("wick", "Read it with me.") } },
            new Def { id = "MEM_G1_WateringCan", trigger = "CLUE_WATERING_CAN", category = WWMemoryCategory.Discovery, chapter = G1, location = "By Big Sun", snapshot = "Snap_WateringCan",
                title = "The Watering Can",
                description = "I found the watering can the gardeners use for Big Sun.",
                outcome = "It's kept right next to Big Sun.",
                cast = new[] { ("wick", "Spotted it first.") } },
            new Def { id = "MEM_G1_Tracks", trigger = "CLUE_COMPOST_TRACKS", category = WWMemoryCategory.Discovery, chapter = G1, location = "The Compost Path", snapshot = "Snap_Tracks",
                title = "Tracks to the Compost",
                description = "Little tracks lead toward the compost heap.",
                outcome = "Someone has been walking this way!",
                cast = new[] { ("wick", "Followed the tracks with me.") } },
            new Def { id = "MEM_G1_Footprints", trigger = "CLUE_SHED_FOOTPRINTS", category = WWMemoryCategory.Discovery, chapter = G1, location = "The Path to the Shed", snapshot = "Snap_Footprints",
                title = "Footprints to the Shed",
                description = "Footprints lead toward Bramble's shed.",
                outcome = "Bramble must walk here every day.",
                cast = new[] { ("wick", "Followed the footprints with me.") } },
            new Def { id = "MEM_G1_CaseBoard", trigger = "AllCluesFound", category = WWMemoryCategory.Milestone, chapter = G1, location = "Threadwell Green", snapshot = "Snap_Gathering",
                title = "A Full Case Board",
                description = "I found every clue and met everyone on my Case Board.",
                outcome = "Wick says I'm a very good noticer!",
                cast = new[] { ("wick", "Helped me put it all together.") } },
        };
    }
}
