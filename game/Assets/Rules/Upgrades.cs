// Everything the yard sells. Costs are in units; Upgrades.Price turns them into money for the town you are in.
using System;
using System.Collections.Generic;

namespace DBF.Rules
{
    /// What the contract's UpgradeDef cannot say: when a thing becomes part of the head start, and what it sits beside.
    public sealed class UpgradeInfo
    {
        public UpgradeDef Def;
        public double Units;         // cost before the town's price level
        public int Head;             // from this town on it comes free with the crane. 9 = never, you keep it because you bought it
        public string Slot = "";     // only one thing in a slot is in use at a time: "head" (what hangs on the hook), "line" (what it hangs from)
    }

    public static class UpgradeBook
    {
        /// Price level per town: money is worth less in the City.
        public static readonly double[] Scale = { 1, 8, 58, 370, 2100, 2100 };
        /// Older things get cheaper, in the new town's money.
        const double OldStock = 0.62;

        static UpgradeInfo U(string id, string name, Station st, int town, double units, int head, string line, string needs = "", string excludes = "", bool verb = false, string slot = "", string icon = "")
            => new UpgradeInfo
            {
                Units = units, Head = head, Slot = slot,
                Def = new UpgradeDef { Id = id, Name = name, Station = st, Town = town, Cost = units, Needs = needs, Excludes = excludes, ChangesVerb = verb, Line = line, Icon = icon == "" ? id : icon }
            };

        public static List<UpgradeInfo> Build() => new List<UpgradeInfo>
        {
            // ---- the ball ----
            U("ball2", "The two tonner", Station.Ball, 0, 34, 1, "Nearly twice the ball, so it stops asking walls and starts telling them.", icon: "ball_iron"),
            U("spikes", "Spikes", Station.Ball, 0, 120, 9, "Cracks run on from wherever you hit, like a dropped plate.", verb: true, icon: "ball_spiked"),
            U("ball3", "The four tonner", Station.Ball, 1, 60, 2, "Goes in one side of a front room and out of the other.", "ball2", icon: "ball_iron"),
            U("second", "A second ball", Station.Ball, 1, 170, 9, "Hangs under the first and arrives a moment later, like a younger brother.", verb: true, icon: "ball_iron"),
            U("ball4", "The seven tonner", Station.Ball, 1, 230, 3, "Kev measured it against the van. The van is lighter.", "ball3", icon: "ball_iron"),
            U("piano", "The wrecking piano", Station.Ball, 2, 70, 9, "Wide, wooden and out of tune, so it takes a whole floor at once and plays a chord.", excludes: "bell", verb: true, slot: "head", icon: "ball_piano"),
            U("bell", "The chapel bell", Station.Ball, 2, 70, 9, "Every blow rings through the building and the cracks go with it.", excludes: "piano", verb: true, slot: "head", icon: "ball_bell"),
            U("ball5", "The ten tonner", Station.Ball, 2, 290, 4, "The crane leans when it swings. That is normal now.", "ball4", icon: "ball_iron"),
            U("third", "A third ball", Station.Ball, 3, 180, 9, "Three in a row on one line: hit high, hit middle, hit low.", "second", verb: true, icon: "ball_iron"),
            U("furnace", "The furnace ball", Station.Ball, 3, 95, 9, "Hollow, stoked and glowing, it sets light to timber and softens steel.", excludes: "magnet", verb: true, slot: "head", icon: "ball_furnace"),
            U("magnet", "The magnet ball", Station.Ball, 3, 95, 9, "Steel comes to meet it and stays, so the ball gets heavier all day.", excludes: "furnace", verb: true, slot: "head", icon: "ball_magnet"),
            U("ball6", "The seventeen tonner", Station.Ball, 3, 330, 5, "It has its own number plate.", "ball5", icon: "ball_iron"),

            U("ball7", "The thirty tonner", Station.Ball, 4, 300, 9, "It does not swing so much as arrive. Two lampposts have been moved for it.", "ball6", icon: "ball_iron"),
            U("fork", "The tuning fork", Station.Ball, 3, 190, 9, "Bolted to the hook, out of the old chapel organ. Whatever you hit hums, and the cracks follow the note a long way.", verb: true, icon: "hook"),

            // ---- the chain ----
            U("chain2", "A longer chain", Station.Chain, 0, 38, 1, "The ball hangs at knee height and takes a wall's feet away.", icon: "chain_spool"),
            U("winch", "The winch", Station.Chain, 0, 55, 9, "Pointer up, ball up: you choose which floor to visit.", verb: true, icon: "winch"),
            U("winch2", "A quicker winch", Station.Chain, 1, 45, 3, "The ball climbs a storey in the time it takes to say so.", "winch", icon: "winch"),
            U("slip", "The slip hook", Station.Chain, 1, 65, 9, "Hold to let the ball fly, press again to reel it home.", verb: true, icon: "slip_hook"),
            U("bungee", "The bungee", Station.Chain, 1, 80, 9, "Stretches, waits, and comes back with interest.", excludes: "bar", verb: true, slot: "line", icon: "bungee"),
            U("bar", "The rigid bar", Station.Chain, 1, 80, 9, "No slack and no waiting: the ball goes exactly where you shove it.", excludes: "bungee", verb: true, slot: "line", icon: "rigid_bar"),
            U("saw", "The saw chain", Station.Chain, 2, 110, 9, "Drag the chain over a wall and it goes through like cheese wire.", verb: true, icon: "chain_saw"),
            U("chain3", "Anchor chain", Station.Chain, 2, 75, 4, "Off a real ship: it reels in short enough to come down on a roof from above.", "winch", icon: "chain_spool"),

            U("winch3", "The lift motor", Station.Chain, 4, 150, 9, "Came out of a department store: top floor and back before the bell stops ringing.", "winch2", icon: "winch"),

            // ---- the engine ----
            U("tracks2", "Greased tracks", Station.Engine, 0, 80, 1, "The crane gets to the other end of your swing before the ball does.", icon: "tracks"),
            U("tracks3", "The bus engine", Station.Engine, 1, 75, 2, "Out of the number 9 to Tanner's Row, and still in a hurry.", "tracks2", icon: "engine"),
            U("flywheel", "The flywheel", Station.Engine, 1, 130, 9, "Turn in time with the ball and the crane adds a shove of its own.", verb: true, icon: "flywheel"),
            U("tracks4", "Twin exhausts", Station.Engine, 2, 130, 3, "Full speed in a crane's length, and the pigeons have moved out.", "tracks3", icon: "engine"),
            U("thumper", "The thumper", Station.Engine, 2, 165, 9, "Drops a weight on the road, and everything already cracked reconsiders.", verb: true, icon: "thumper"),
            U("dyn1", "Two sticks of dynamite", Station.Engine, 3, 110, 9, "Tap the building to place them, light the fuse, and look casual.", verb: true, icon: "dynamite"),
            U("dyn2", "A box of dynamite", Station.Engine, 3, 150, 9, "Four sticks a shift, so you can do both ends of the same idea.", "dyn1", icon: "dynamite_box"),
            U("tracks5", "The locomotive engine", Station.Engine, 3, 220, 5, "The crane now arrives before you have decided to go.", "tracks4", icon: "engine"),
            U("dyn3", "The good box", Station.Engine, 4, 250, 9, "Seven sticks a shift. Dad signed for it and we do not discuss how.", "dyn2", icon: "dynamite_box"),

            U("flywheel2", "The second flywheel", Station.Engine, 4, 220, 9, "The first one was lonely: a swing in good time now gets nearly twice the shove.", "flywheel", icon: "flywheel"),

            // ---- the boom ----
            U("boom2", "A boom section", Station.Boom, 0, 130, 1, "Two and a half metres more crane, so upstairs is on the round.", icon: "boom_section"),
            U("boom3", "The lattice boom", Station.Boom, 1, 85, 2, "High enough to look a chimney in the eye.", "boom2", icon: "boom_section"),
            U("floods", "Floodlights", Station.Boom, 1, 95, 9, "Work on past sunset: every shift is nine seconds longer and much prettier.", verb: true, icon: "floodlight"),
            U("boom4", "The fourth section", Station.Boom, 1, 210, 3, "Eighteen metres. The seagulls have started using it.", "boom3", icon: "boom_section"),
            U("boom5", "The hotel boom", Station.Boom, 2, 270, 4, "Reaches the top floor of anything with a lift.", "boom4", icon: "boom_section"),
            U("boom6", "The tower boom", Station.Boom, 3, 310, 5, "Has a red light on the end, for aeroplanes.", "boom5", icon: "boom_section"),
            U("floods2", "Night permit", Station.Boom, 4, 230, 9, "Mr Pell signed it with his eyes shut: nine more seconds, under stadium lamps.", "floods", icon: "floodlight"),

            U("golden", "The golden hour", Station.Boom, 4, 190, 9, "The lamps come on for the last fifteen seconds and so does everybody's wallet: whatever comes down then pays three times over.", "floods", verb: true, icon: "floodlight"),

            // ---- the crew ----
            U("spotter", "The spotter", Station.Crew, 0, 70, 9, "Maureen's binoculars: whatever is about to give way glows.", verb: true, icon: "binoculars"),
            U("sweep1", "A lad with a broom", Station.Crew, 0, 65, 2, "Clears the settled rubble while you work, so the ball has somewhere to go.", icon: "broom"),
            U("kev", "Kev on the lever", Station.Crew, 0, 150, 9, "Let go of everything and Kev swings it, badly and with feeling.", verb: true, icon: "hi_vis"),
            U("urn", "The tea urn", Station.Crew, 1, 34, 9, "Nobody goes to the cafe any more, so the sun gets six seconds further before anyone looks at it.", icon: "tea_urn"),
            U("mattress", "The mattress", Station.Crew, 1, 42, 9, "Goes over the thing we are keeping and catches the first lump that lands on it.", verb: true, icon: "mattress"),
            U("goose", "Barbara", Station.Crew, 1, 75, 9, "Tap a loose bit and the goose fetches it, on her terms.", verb: true, icon: "goose"),
            U("photo", "The photographer", Station.Crew, 1, 80, 9, "Pays at dusk for the biggest single fall of the day. He likes a tall one.", icon: "camera"),
            U("sweep2", "A proper gang", Station.Crew, 2, 85, 4, "Three brooms and an argument: the heap goes down as fast as you make it.", "sweep1", icon: "broom"),
            U("kev2", "Kev gets his ticket", Station.Crew, 2, 130, 9, "He passed. He now swings in time, and mentions it.", "kev", icon: "hi_vis"),
            U("sweep3", "The road sweeper", Station.Crew, 3, 110, 5, "A lorry with brushes. Nothing settles in front of it for long.", "sweep2", icon: "road_sweeper"),

            U("film", "The film crew", Station.Crew, 4, 200, 9, "They pay twice what the photographer pays, and big falls start counting at half the size.", "photo", icon: "camera"),

            U("band", "The brass band", Station.Crew, 2, 130, 9, "They play while things are falling. Bring one fall down on the heels of the last and each pays more than the one before.", verb: true, icon: "gramophone"),
            U("saturday", "The Saturday permit", Station.Crew, 2, 120, 9, "Mr Pell has looked into it, and Saturday is a kind of Friday. One more day before you are late.", icon: "time_clock"),
            U("nightcrew", "The night crew", Station.Crew, 3, 135, 9, "Two brothers with a barrow. Leave them a building that is two thirds down and there is nothing there in the morning.", icon: "broom"),
            U("clerk", "The clerk of works", Station.Crew, 3, 110, 9, "Pays for every day of the week that you did not need.", icon: "time_clock"),
            U("bookie", "The bookmaker", Station.Crew, 4, 70, 9, "Takes bets on you. Beat your own biggest fall of the day and he pays out, as often as you can do it. Start small.", verb: true, icon: "radio"),

            // ---- sorting ----
            U("skip", "A second skip", Station.Sorting, 0, 50, 2, "It starts every morning empty, and whatever lands in it first pays double. So make the first swing count.", icon: "skip"),
            U("bricks", "Brick cleaning", Station.Sorting, 1, 62, 9, "Two retired bricklayers and a hammer each. A brick that comes down whole is worth more than twice as much, a smashed one is only a smashed one.", icon: "brick_stack"),
            U("copper", "Copper pipes", Station.Sorting, 1, 48, 9, "Burst a water pipe and we strip the copper, there and then. Baths, boilers and cookers pay four times over.", icon: "copper_coil"),
            U("slates", "The slate rack", Station.Sorting, 1, 44, 9, "Slates that come off on their own pay six times over. Slates with a house on top of them pay twice.", icon: "slate_rack"),
            U("auction", "The auction house", Station.Sorting, 2, 100, 9, "A man with a loupe values the new one, and the whole shelf goes on show after every job. The more you have found, the more it takes on the door.", icon: "gavel"),
            U("kiln", "The glass kiln", Station.Sorting, 2, 50, 9, "Break one window after another and each pays more than the last, up to ten times over. Stop, and it goes cold.", verb: true, icon: "kiln"),
            U("magyard", "The magnet yard", Station.Sorting, 2, 110, 9, "Picks the steel and iron out of the heap and pays double, or three times if the magnet ball is on the hook.", icon: "magnet_crane"),
            U("crusher", "The crusher", Station.Sorting, 3, 110, 9, "It has a small mouth. Concrete that you smash pays three times over, concrete that just lies down pays half as much again.", icon: "crusher"),
            U("belt", "The conveyor", Station.Sorting, 3, 160, 9, "It gets going after dinner: whatever comes down in the second half of the day rides up it and is paid for twice.", icon: "conveyor"),
            U("marble", "The marble saw", Station.Sorting, 4, 150, 9, "Worktops want whole slabs. Marble and stone that come away in one piece pay five times over, chips pay double.", icon: "marble_saw"),
        };

        /// What a thing costs in the town you are in. Kept to round, readable numbers.
        public static double Price(UpgradeInfo u, int town)
        {
            int t = Math.Max(0, Math.Min(town, Scale.Length - 1));
            double p = u.Units * Scale[t] * Math.Pow(OldStock, Math.Max(0, Math.Min(t, 4) - u.Def.Town));
            return Round(p);
        }
        public static double Round(double v)
        {
            if (!(v > 0) || double.IsInfinity(v)) return 0;
            if (v < 20) return Math.Round(v);
            double step = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            if (step < 5 && v >= 50) step = 5;
            return Math.Round(v / step) * step;
        }
    }
}
