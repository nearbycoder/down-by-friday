// What the morning is like. About one shift in two something is a little different: the weather, a visitor, a parcel. One line says so, and it is true.
using System;
using System.Collections.Generic;
using DBF.Sim;

namespace DBF.Rules
{
    public sealed class DayCondition
    {
        public string Id = "", Text = "", Help = "", Pays = "";   // Text: the line in the morning. Help: what it does, plainly. Pays: its name on the dusk card
        public int FromTown, ToTown = 5;
        public Func<GameRules, bool> Fits;
    }

    public sealed partial class GameRules
    {
        static DayCondition C(string id, string text, string help, string pays = "", int from = 0, int to = 5, Func<GameRules, bool> fits = null)
            => new DayCondition { Id = id, Text = text, Help = help, Pays = pays, FromTown = from, ToTown = to, Fits = fits };

        public static readonly DayCondition[] DayConditions =
        {
            C("wind", "A stiff wind this morning. Swing with it and it will lend you a shove.", "Turning in time with the ball pushes harder."),
            C("frost", "Hard frost. Brick is brittle until it thaws, and it will not thaw today.", "Blows do a quarter more and cracks run further.", from: 1),
            C("soaked", "It rained all night and the walls drank it. They are heavier and softer to hit, and we are paid by the tonne.", "Rubble pays a third more. Blows do a tenth less.", "Wet rubble"),
            C("parcel", "The quarry has delivered two sticks of dynamite to the wrong address. This is the wrong address.", "Two extra sticks today.", from: 1),
            C("bench", "The scouts have the bench today. They have clubbed together for the biggest fall of the day.", "The biggest single fall pays again at dusk.", "The scouts' collection"),
            C("infants", "The infants are here with a chalkboard, counting falls. A shilling for each one they can hear.", "Every separate fall of any size pays a little. Up to ten.", "The infants' chalkboard"),
            C("quiet", "Mr Pell is inspecting for noise. Bring it down in small pieces and he will sign for a bonus.", "Pays at dusk if no single fall is more than an eighth of the building.", "Quiet working"),
            C("wedding", "There is a wedding at the end of the road at two. They have asked if the first fall could be a good one.", "The first fall of the day pays double.", "The wedding party"),
            C("cart", "A man with a cart is paying double for {0} today, cash, and would rather not say why.", "All {0} pays double today.", "The man with the cart"),
            C("clearance", "A house clearance man is waiting at the gate. He wants the furniture and he does not mind in how many pieces.", "Furniture pays five times over today.", "House clearance"),
            C("lowsun", "Low sun, straight through the cracks. Whatever is about to give way has a bright edge to it.", "Weak places glow today.", fits: r => !r.Active("spotter")),
            C("evening", "Clear sky, long evening. Maureen says nobody is to come home before the light does.", "The shift is ten seconds longer."),
            C("halfday", "Half day. Kev has the dentist. We are being paid for the whole one.", "The shift is twelve seconds shorter and everything pays half as much again.", "The other half of the day"),
            C("insurer", "A man from the insurers has come to look at {1}. He will pay to find it still there at dusk.", "Pays at dusk if it is still standing.", "The insurers", fits: r => r.CurrentJob.KeepNote != ""),
            C("brooms", "The council's street sweepers are on a course, and we are the course.", "Two more brooms today.", from: 1),
            C("barbara", "Barbara was in the van when we unloaded it. She has decided to stay and supervise.", "The goose will fetch loose bits today.", from: 1, fits: r => !r.Active("goose")),
            C("bigtin", "Somebody has left a drum of good grease by the tracks, with no note. The crane is delighted.", "The crane is quicker today."),
            C("dry", "Dry spell. The mortar has gone to biscuit, and it is not only the mortar.", "Cracks run further from every blow."),
        };

        static readonly DayCondition tired = C("tired", "It has had more than a week of us and it is tired. You can hear it. It will not hold out much longer.", "Every blow does more, and less of it has to come down.");

        static uint Mix(uint a, uint b) { uint h = a * 2654435761u ^ (b + 0x9E3779B9u); h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; return h ^ (h >> 16); }

        int dayShift = -1, dayTown = -1, dayJob = -1, dayOwned = -1, dayLevel = -1, daySeed; DayCondition today; string dayText = "", dayHelp = "";
        /// Today's condition, null on an ordinary day. Depends only on the state, so it survives a save and shows in the yard the evening before.
        public DayCondition Today
        {
            get
            {
                if (dayShift == S.Shifts && dayTown == S.Town && dayJob == S.Job && dayOwned == S.Owned.Count && dayLevel == S.OvertimeLevel && daySeed == S.Seed) return today;
                dayShift = S.Shifts; dayTown = S.Town; dayJob = S.Job; dayOwned = S.Owned.Count; dayLevel = S.OvertimeLevel; daySeed = S.Seed; today = null; dayText = dayHelp = "";
                // nothing odd on the first two days, on the first morning in a new town, or once there is nothing left to knock down
                if (S.Shifts < 2 || TownDone || !S.Finished && S.Job == 0 && S.Today == Day.Monday) return null;
                // one day out of every two, never the same one of the pair each time
                uint pair = (uint)(S.Shifts / 2), seed = (uint)S.Seed; if ((Mix(seed, pair) & 1) != (uint)(S.Shifts & 1)) { if (DaysOver > 0) { today = tired; dayText = tired.Text; dayHelp = tired.Help; } return today; }
                // a shuffled deck: every condition comes round before any comes back
                int n = DayConditions.Length, round = (int)(pair / (uint)n), at = (int)(pair % (uint)n); var deck = new int[n]; for (int i = 0; i < n; i++) deck[i] = i;
                for (int i = n - 1; i > 0; i--) { int j = (int)(Mix(seed + 77, (uint)(round * 64 + i)) % (uint)(i + 1)); int q = deck[i]; deck[i] = deck[j]; deck[j] = q; }
                for (int k = 0; k < n; k++)
                {
                    var c = DayConditions[deck[(at + k * 7) % n]]; if (S.Town < c.FromTown || S.Town > c.ToTown || c.Fits != null && !c.Fits(this)) continue;
                    if (c.Id == "quiet" && S.JobDown > 0.6f || c.Id == "bench" && Twist == "scouts" || c.Id == "brooms" && Twist == "council" || c.Id == "barbara" && Twist == "geese") continue;
                    today = c; break;
                }
                if (today != null) { string keep = CurrentJob.KeepNote; dayText = string.Format(Inv, today.Text, CartName, keep); dayHelp = string.Format(Inv, today.Help, CartName, keep); }
                return today;
            }
        }
        /// One line for the morning, or empty. It says something true about today.
        public string DayNote => Today != null ? dayText : "";
        /// What today's line does for you, plainly, or empty.
        public string DayHelp => Today != null ? dayHelp : "";
        string DayId => Today != null ? Today.Id : "";

        // the man with the cart wants whatever this town is mostly made of, one thing at a time
        static readonly Mat[][] cartWants = { new[] { Mat.Timber, Mat.Brick }, new[] { Mat.Brick, Mat.Timber, Mat.Tile }, new[] { Mat.Brick, Mat.Concrete, Mat.Timber }, new[] { Mat.Concrete, Mat.Steel, Mat.Brick }, new[] { Mat.Concrete, Mat.Steel, Mat.Glass }, new[] { Mat.Brick, Mat.Timber, Mat.Steel } };
        public Mat CartMat { get { var l = cartWants[Math.Max(0, Math.Min(5, S.Town))]; return l[(int)(Mix((uint)S.Seed + 5, (uint)S.Shifts) % (uint)l.Length)]; } }
        string CartName { get { switch (CartMat) { case Mat.Tile: return "slate"; default: return Tuning.MatNames[(int)CartMat]; } } }

        void DayCrane(CraneSpec c)
        {
            switch (DayId)
            {
                case "wind": c.Flywheel = Math.Min(1f, c.Flywheel + 0.45f); break;
                case "frost": c.DamageScale *= 1.25f; c.CrackSpread = Math.Min(1f, c.CrackSpread + 0.35f); break;
                case "soaked": c.DamageScale *= 0.9f; break;
                case "dry": c.CrackSpread = Math.Min(1f, c.CrackSpread + 0.55f); break;
                case "parcel": c.Dynamite += 2; break;
                case "lowsun": c.Spotter = true; break;
                case "brooms": c.Sweepers += 2; break;
                case "barbara": c.Goose = true; break;
                case "bigtin": c.TipSpeed *= 1.22f; c.TipAccel *= 1.3f; break;
            }
        }
        float DaySeconds => DayId == "evening" ? 10f : DayId == "halfday" ? -12f : 0f;
        /// What today adds to a tonne that comes down, 0 = nothing.
        double DayBonus(Mat m)
        {
            switch (DayId) { case "soaked": return 0.35; case "halfday": return 0.5; case "wedding": return fallsToday == 0 ? 1 : 0; case "cart": return m == CartMat || m == Mat.Iron && CartMat == Mat.Steel ? 1 : 0; default: return 0; }
        }
        double DayDusk(ISite site, double v)
        {
            double share = comboTotal > 0 ? biggest / comboTotal : 0, downToday = 0; for (int i = 0; i < tonnes.Length; i++) downToday += tonnes[i]; if (comboTotal > 0) downToday /= comboTotal;
            switch (DayId)
            {
                case "bench": return v * 0.45 * Math.Min(1, share);
                case "quiet": return downToday > 0.05 && loudest <= 0.125 ? v * 0.14 : 0;
                case "insurer": return site != null && site.KeepIntact && downToday > 0.03 ? v * 0.10 : 0;
                default: return 0;
            }
        }
    }
}
