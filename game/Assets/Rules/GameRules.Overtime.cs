// Overtime: whatever Blueprints.Overtime really built, given a name, an owner and two honest lines. Nothing here is guessed: it is read off the drawing.
using System;
using System.Collections.Generic;
using DBF.Sim;

namespace DBF.Rules
{
    public sealed partial class GameRules
    {
        JobDef overtime; double overtimeValue; int overtimeFor = -1, overtimeSeed;

        static readonly string[][] otUse =
        {
            new[] { "lodging house", "Hotel Miramar", "guest house", "nurses' home", "Station Hotel" },
            new[] { "offices", "Exchange Chambers", "rates office", "insurance office", "Ministry annexe" },
            new[] { "amusements", "Palace of Fun", "bingo hall", "Electric Theatre", "winter gardens" },
            new[] { "works", "boiler house", "laundry", "dye works", "bottling plant" },
            new[] { "warehouse", "Bonded Stores", "depository", "auction rooms", "seed merchant's" },
        };
        static readonly string[][] otClient =
        {
            new[] { "Mrs Ruddock's sister", "The housekeeper", "A Mr Smith and a Mrs Smith", "The Miramar Residents", "Matron" },
            new[] { "Facilities, a different one", "The Borough Treasurer", "Somebody in Claims", "The typing pool", "A Ministry" },
            new[] { "Winnie Sparks's cousin", "The bingo caller", "The Entertainments Committee", "A man with a monkey", "The organist" },
            new[] { "Works Manager (permanent)", "The stoker", "Shift B", "The Laundry Workers' Choir", "The bottling line" },
            new[] { "The night watchman", "Customs and Excise", "The auctioneer", "A family of pigeons, per Mr Pell", "The seed merchant" },
        };
        static readonly string[] otStreet = { "Lantern Street", "Gasworks Lane", "Marine Parade", "Mill Street", "Canal Side", "Old Station Road", "Orchard Rise", "Paradise Row", "Foundry Hill", "The Strand", "Pudding Lane", "Coronation Road" };
        static readonly string[] otBrief =
        {
            "{0} metres of {1}, and somebody has already sold the plot.", "{1}, mostly, {0} metres to the top. It has been empty since the lift stopped.", "Put up in a hurry out of {1}. {0} metres high and proud of it.",
            "{0} metres up, {2} across, {1} all through. Nobody can remember who asked for it.", "{1} on the outside. {0} metres of other people's decisions on the inside.", "It is {0} metres high, it is {1}, and it is in the way of a bus lane.",
            "Listed, then unlisted, then listed as missing. It is {0} metres of {1}.", "{0} metres of {1}. The last surveyor went in with a pencil and came out without it."
        };
        static readonly string[][] otBriefUse =
        {
            new[] { "All the beds are made. Do not ask.", "Breakfast was at eight. It was never at eight.", "There is a bath on every other floor, so mind the odd ones.", "Every key is on its hook except one." },
            new[] { "The desks are still in rows. They will not be for long.", "There is a meeting at three. It will have to be outside.", "Somebody has left a plant with instructions.", "The filing is up to date, which is a pity." },
            new[] { "The machines still have pennies in them. Listen as they fall.", "Mind the prizes. Nobody ever has.", "It was all done with mirrors. Seven years each.", "The music stops when you do." },
            new[] { "The boilers are cold. We looked twice this time.", "It hummed for fifty years. Give it a last note.", "Everything heavy is on the wrong floor.", "The whistle still goes at five. We do not know how." },
            new[] { "Full of crates. None of them are labelled and one of them ticks.", "It has held more than it should for longer than it should.", "Everything that nobody came back for.", "The floors were built to take it. The walls were not asked." },
        };
        static readonly string[] otDone =
        {
            "Down, and swept, and on time. They have already started on another one.", "I came to complain about the noise and stayed for the last wall. Send the bill.", "We watched from the bus. The driver went round twice.",
            "There was a view behind it the whole time. We feel a bit silly.", "My mother worked there. She would like a brick, and to shake somebody's hand.", "You left it tidier than we ever did.",
            "Very satisfactory. We enclose the money and a slice of something.", "Forty years I walked round that building. This morning I walked across.", "The pigeons have moved next door and seem happier.",
            "The plot looks smaller now it is empty. Everybody says so.", "I had a speech ready. You had finished before I found my glasses.", "The new people want theirs shorter. We told them it makes no odds to you."
        };
        static readonly string[] otLate =
        {
            "Down. No rush, there will be another.", "It outlasted the week, and we grew rather fond of it. Then you fixed that.", "Late, but it was late going up as well.",
            "We had to move the ribbon cutting. The ribbon has never looked better.", "It gave you a fight. It never did that for us.", "Nobody minded. The cafe opposite would like you to be late again."
        };
        static string Cap1(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// The drawing the game builds for this level. Same call, same seed.
        JobDef OvertimeJob()
        {
            if (overtime != null && overtimeFor == S.OvertimeLevel && overtimeSeed == S.Seed) return overtime;
            int level = Math.Max(1, S.OvertimeLevel); var bp = Blueprints.Overtime(level, S.Seed + level); uint seed = (uint)(S.Seed * 977 + level);
            T one<T>(T[] a, uint salt) => a[(int)(Mix(seed, salt) % (uint)a.Length)];
            // what it is made of, by weight, and what was going on inside
            double red = 0, stock = 0, white = 0, concrete = 0, steel = 0, stone = 0, all = 0; int beds = 0, desks = 0, fun = 0, plant = 0, crates = 0; bool sign = false, tank = false; float bottom = 0;
            foreach (var b in bp.Blocks)
            {
                if ((b.Flags & BlockFlags.Keep) != 0) continue;
                if (b.Prop >= 0) switch (Props.All[b.Prop].Name)
                {
                    case "bed": case "wardrobe": case "bathtub": case "sofa": case "armchair": beds++; break; case "desk": case "filing_cabinet": case "server": desks++; break; case "arcade": case "vending": fun += 2; break;
                    case "boiler": case "control_desk": plant += 2; break; case "crate": case "barrel": crates++; break;
                }
                else
                {
                    double m = Tuning.Density[(int)b.Mat] * 4 * b.Hx * b.Hy; all += m; bottom = Math.Max(bottom, b.Lx + b.Hx);
                    switch (b.Mat)
                    {
                        case Mat.Brick: if (b.Skin == 1) stock += m; else if (b.Skin == 2) white += m; else red += m; break; case Mat.Concrete: concrete += m; break; case Mat.Stone: case Mat.Marble: stone += m; break;
                        case Mat.Steel: case Mat.Glass: steel += m * 1.6; if (b.Mat == Mat.Steel && (b.Flags & BlockFlags.Lit) != 0) sign = true; break; case Mat.Iron: if (b.Hx > 0.8f) tank = true; break;
                    }
                }
            }
            if (!(all > 0)) all = 1; double top = 0; string stuff = "brick"; void best(double m, string n) { if (m > top) { top = m; stuff = n; } }
            best(red, "red brick"); best(stock, "yellow brick"); best(white, "white painted brick"); best(stone * 1.1, "stone"); best(steel * 1.2, "steel and glass"); best(concrete * (bp.Height > 14 ? 0.5 : 0.7), "concrete");
            int use = 0, most = beds; if (desks * 1.2 > most) { use = 1; most = (int)(desks * 1.2); } if (fun > most) { use = 2; most = fun; } if (plant > most) { use = 3; most = plant; } if (crates > most) use = 4;
            bool tall = bp.Height > bp.Width * 1.25f, wide = bp.Width > bp.Height * 1.5f; string noun = one(otUse[use], 1), name; bool proper = char.IsUpper(noun[0]);
            string shape = sign && Mix(seed, 2) % 2 == 0 ? "with the sign" : tall ? one(new[] { "tall", "narrow", "upright" }, 3) : wide ? one(new[] { "long", "low", "wide" }, 3) : one(new[] { "old", "square", "corner" }, 3);
            if (proper) name = "The " + noun; else if (shape == "with the sign") name = "The " + noun + " with the sign"; else name = "The " + shape + " " + noun;
            string metres = Math.Round(bp.Height).ToString(Inv), across = Math.Round(bp.Width).ToString(Inv);
            string l1 = Cap1(string.Format(Inv, one(otBrief, 4), metres, stuff, across)), l2 = one(otBriefUse[use], 5);
            if (tank && Mix(seed, 6) % 3 == 0) l2 = "The tank on the roof is full. Think about when, not if."; else if (sign && Mix(seed, 6) % 3 == 1) l2 = "The letters on the roof stay lit until they cannot.";
            overtimeValue = UpgradeBook.Round(300000 * Math.Pow(1.18, Math.Min(S.OvertimeLevel + 1, 120)));
            byte weather = (byte)(Mix(seed, 7) % 7); float[] h = one(new[] { new[] { 7.5f, 14f }, new[] { 9f, 17f }, new[] { 12f, 19.5f }, new[] { 15f, 20.5f }, new[] { 17f, 21f } }, 8);
            overtime = new JobDef
            {
                // Blueprint is only used in the moment before overtime level 1 starts; from then on the game asks for the drawing by level
                Id = "overtime", Blueprint = "endhouse", Town = Math.Min(S.Town, YardTown), Index = level % 5, Name = name, Address = (1 + Mix(seed, 9) % 90).ToString(Inv) + " " + one(otStreet, 10), Client = one(otClient[use], 1),
                Brief = l1 + "\n" + l2, Keepsake = "", KeepNote = bp.KeepNote ?? "", DoneNote = otDone[(level * 5 + S.Seed) % otDone.Length], LateNote = otLate[(level + S.Seed) % otLate.Length],
                Pay = UpgradeBook.Round(overtimeValue * 0.3), Rate = overtimeValue / all, Hour0 = h[0], Hour1 = h[1], Weather = weather
            };
            overtimeFor = S.OvertimeLevel; overtimeSeed = S.Seed; return overtime;
        }
    }
}
