// Wickwood - authored content for Friends of Wickwood and the World Map (data only, no UI).
// WWFriendsBuild copies it into Resources/WickwoodJournalDB the first time; after that edit the database in the
// Inspector (re-running the builder only fills in fields that are still empty).
namespace Wickwood.EditorTools
{
    public static class WWFriendsContent
    {
        // ------------------------------------------------------------------ friends (ids match WWJournalContent.People)
        public struct Friend { public string id, tagline, home, rel; public string[] traits; public bool companion; }
        public static readonly Friend[] Friends =
        {
            new Friend { id = "wick",       companion = true, home = "lantern_tree",    tagline = "My lantern guide and best friend.",          traits = new[] { "Bright", "Wise", "Encouraging" } },
            new Friend { id = "bramble",    rel = "Bramble",  home = "brambles_shed",   tagline = "The gentle gardener of Threadwell Green.",    traits = new[] { "Gentle", "Hard-working", "Shy" } },
            new Friend { id = "fen",        rel = "Fen",      home = "fens_house",      tagline = "Keeper of the grove, who loves Big Sun.",     traits = new[] { "Caring", "Passionate", "Honest" } },
            new Friend { id = "pip",        rel = "Pip",      home = "pips_treehouse",  tagline = "The moss sprite who notices little things.",  traits = new[] { "Observant", "Curious", "Truthful" } },
            new Friend { id = "rook",       rel = "Rook",     home = "compost_mud",     tagline = "The watchful keeper of the compost heap.",    traits = new[] { "Watchful", "Fair", "Calm" } },
            new Friend { id = "gardener",                     home = "beehive",         tagline = "Grows the prettiest flowers by the hive.",    traits = new[] { "Proud", "Careful", "Kind" } },
            new Friend { id = "beefriend",                    home = "beehive",         tagline = "A friend to every buzzing bee.",              traits = new[] { "Loyal", "Cheerful", "Protective" } },
            new Friend { id = "neighbour",                    home = "compost_mud",     tagline = "Walks the muddy path every morning.",         traits = new[] { "Practical", "Friendly", "Careful" } },
            new Friend { id = "pathhelper",                   home = "compost_mud",     tagline = "Always first to grab a shovel.",              traits = new[] { "Helpful", "Brave", "Hard-working" } },
        };

        // ------------------------------------------------------------------ places (positions are X / Z in Village_Main)
        public struct Place
        {
            public string id, mapName, name, tagline, description, snapshot, scene;
            public float x, z, radius, lx, ly; public bool story;
            public string[] residents, memories;
        }
        static Place P(string id, string mapName, string name, float x, float z, float r, float lx, float ly, bool story, string snap, string tagline, string desc,
                       string scene = null, string[] residents = null, string[] memories = null)
            => new Place { id = id, mapName = mapName, name = name, x = x, z = z, radius = r, lx = lx, ly = ly, story = story, snapshot = snap, tagline = tagline, description = desc,
                           scene = scene, residents = residents ?? new string[0], memories = memories ?? new string[0] };

        public static readonly Place[] Places =
        {
            P("lantern_tree", "The Lantern Tree", "The Lantern Tree", 0, 48, 12, 0, 40, false, "Snap_Place_LanternTree",
              "Where Wick's light first glowed", "A great old tree hung with lanterns at the top of the village. Wick says it's the oldest light in Wickwood.", residents: new[] { "wick" }),
            P("menders_home", "The Mender’s Home", "The Mender’s Home", -15, 33.5f, 8, -10, 40, false, "Snap_Place_Home",
              "My cosy little home", "A round, warm cottage with a felt roof. A good place to rest and plan the next adventure.", "Cottage_Interior"),
            P("greenhouse", "The Greenhouse", "The Greenhouse", -24, 21, 7, -110, 0, false, "Snap_Place_Greenhouse",
              "Where seedlings grow strong", "A glass house full of sprouts and seedlings, kept snug and warm all year round.", "Greenhouse_Area"),
            P("threadwell_green", "Threadwell Green", "Threadwell Green", 0, 0, 12, 0, -42, true, "Snap_BigSun",
              "The heart of the village", "The village green where Big Sun, the garden's brightest flower, grows. Everyone meets here.",
              residents: new[] { "bramble", "fen", "pip" }, memories: new[] { "Threadwell Green", "By Big Sun", "The Garden Checklist" }),
            P("brambles_shed", "Bramble’s Shed", "Bramble’s Shed", -13, 9, 7, -96, 40, true, "Snap_Shed",
              "Seeds, tools and a squeaky latch", "Bramble's tidy garden shed, full of seed packets, watering cans and a latch that needs fixing.",
              residents: new[] { "bramble" }, memories: new[] { "Bramble's Shed", "The Path to the Shed" }),
            P("fens_house", "Fen’s House", "Fen’s House", 13.5f, 11, 7, 70, 40, true, "Snap_FenTalk",
              "Home of the grove keeper", "Fen's leafy house beside the grove. Fen keeps a careful eye on Big Sun from here.",
              residents: new[] { "fen" }, memories: new[] { "Fen's House" }),
            P("pips_treehouse", "Pip’s Treehouse", "Pip’s Treehouse", 27, 3, 7, 30, -40, true, "Snap_KiteFriend",
              "A lookout for noticing little things", "A treehouse with a rope ladder and a view over the meadow. Pip spots everything from up here.",
              residents: new[] { "pip" }, memories: new[] { "Pip's Treehouse", "The Kite Meadow" }),
            P("beehive", "The Beehive", "The Beehive", -14, -10, 7, -80, -38, true, "Snap_Bees",
              "Buzzing with busy bees", "A cheerful hive beside the flower beds. The bees help every flower in the garden grow.",
              residents: new[] { "gardener", "beefriend" }, memories: new[] { "The Beehive" }),
            P("compost_mud", "Compost & Mud", "Compost & Mud", 12.5f, -17, 8, 60, -40, true, "Snap_Rook",
              "Where old leaves become new soil", "Rook's compost heap and the path that turns muddy after rain. Mind your step!",
              residents: new[] { "rook", "neighbour", "pathhelper" }, memories: new[] { "Compost", "Muddy Path" }),
            P("village_gate", "Village Gate", "The Flower Gate", 0, -26, 9, -10, -40, false, "Snap_Place_Gate",
              "The way into Threadwell", "A flower-covered archway that welcomes everyone into the village."),
            P("whispering_woods", "Whispering Woods", "The Whispering Woods", -55, 4, 22, 0, 42, false, "Snap_Place_Woods",
              "Tall trees and soft whispers", "A deep, quiet forest to the west where the leaves seem to whisper secrets.", "Forest_Area"),
            P("hidden_cave", "Hidden Cave", "The Hidden Cave", -63.5f, -12.5f, 9, 0, -42, false, "Snap_Place_Cave",
              "A secret tucked into the hills", "A cave hidden among mossy rocks. Who knows what's waiting inside?"),
            P("fallen_path", "The Fallen Path", "The Fallen Path", 33, -31, 12, 0, -42, false, "Snap_Place_FallenPath",
              "Where an old tree came down", "A winding path where a great tree once fell. Now flowers grow along its trunk."),
            P("sunny_gardens", "To the Sunny Gardens", "The Sunny Gardens", 46, -6, 6, 20, -40, false, "Snap_Place_Gardens",
              "Rows of flowers in the sunshine", "Bright gardens to the east, full of flower rows and happy bees.", "Garden_Area"),
        };

        // ------------------------------------------------------------------ pictures for places that have no memory snapshot yet
        // camera X / Z, height above the ground there, look-at X / Z, look height, field of view
        public struct Shot { public string name; public float cx, cz, ch, lx, lz, lh, fov; }
        public static readonly Shot[] Shots =
        {
            new Shot { name = "Snap_Place_LanternTree", cx = 3,   cz = 31,  ch = 2.2f, lx = 0,     lz = 46,    lh = 5.5f, fov = 55 },
            new Shot { name = "Snap_Place_Home",        cx = -7,  cz = 25,  ch = 2.0f, lx = -15,   lz = 33.5f, lh = 2.2f, fov = 50 },
            new Shot { name = "Snap_Place_Greenhouse",  cx = -15, cz = 14,  ch = 2.0f, lx = -24,   lz = 21,    lh = 2.2f, fov = 50 },
            new Shot { name = "Snap_Place_Gate",        cx = 1,   cz = -37, ch = 1.8f, lx = 0,     lz = -26,   lh = 2.6f, fov = 50 },
            new Shot { name = "Snap_Place_Woods",       cx = -46, cz = 16,  ch = 2.0f, lx = -60,   lz = 9,     lh = 3.0f, fov = 55 },
            new Shot { name = "Snap_Place_Cave",        cx = -53, cz = -6,  ch = 2.2f, lx = -63.5f, lz = -12.5f, lh = 1.5f, fov = 50 },
            new Shot { name = "Snap_Place_FallenPath",  cx = 25,  cz = -23, ch = 2.0f, lx = 33,    lz = -31,   lh = 1.2f, fov = 52 },
            new Shot { name = "Snap_Place_Gardens",     cx = 37,  cz = -2,  ch = 2.0f, lx = 46,    lz = -6,    lh = 1.5f, fov = 50 },
        };
    }
}
