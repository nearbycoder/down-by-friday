// The jobs: who lived there, what it is worth, what to leave standing and the letter afterwards.
using System;
using System.Collections.Generic;

namespace DBF.Rules
{
    public static class JobBook
    {
        /// Extra facts the contract's JobDef has no room for.
        public sealed class Info { public double Value; public float Tonnes; }
        public static readonly Dictionary<string, Info> More = new Dictionary<string, Info>();

        static JobDef J(int town, int index, string id, string name, string address, string client, double value, float tonnes, float h0, float h1, byte weather,
            string keepsake, string keep, string brief, string done, string late)
        {
            More[id] = new Info { Value = value, Tonnes = tonnes };
            return new JobDef
            {
                Id = id, Blueprint = id, Town = town, Index = index, Name = name, Address = address, Client = client, Brief = brief,
                Keepsake = keepsake, KeepNote = keep, DoneNote = done, LateNote = late,
                Pay = UpgradeBook.Round(value * 0.30), Rate = value / tonnes, Hour0 = h0, Hour1 = h1, Weather = weather
            };
        }

        static readonly List<JobDef> all = Make();   // must stay below More: static fields start in order
        public static List<JobDef> Build() => new List<JobDef>(all);
        static List<JobDef> Make()
        {
            return new List<JobDef>
            {
                // ---- 0. Nether Wallop Lane ----
                J(0, 0, "shed", "The garden shed", "Plot 9, Nether Wallop Lane allotments", "Mr Bickerstaff", 75, 0.7f, 7f, 12.5f, 0, "gnome", "the bench",
                    "One shed. It has leaned since the Jubilee.\nLeave the bench. He has his tea on it.",
                    "Very tidy. I had my tea on the bench and looked at where the shed was. You can see the church from here. Forty years and I never knew.\nH. Bickerstaff",
                    "I said take your time, and you did. The bench came through it. I have been bringing people to look at the gap.\nH. Bickerstaff"),
                J(0, 1, "greenhouse", "The greenhouse", "Plot 14, Nether Wallop Lane allotments", "Mrs Okafor", 90, 2.2f, 7.5f, 13f, 1, "trophy", "the flower bed",
                    "Mostly glass, some putty, one wasp.\nThe dahlias are entered for Saturday. Mind them.",
                    "The dahlias took second. Mr Bickerstaff took first with a leek, and I have asked for a recount.\nG. Okafor",
                    "You missed the show but the judges came to watch you instead. Nobody has ever clapped at my greenhouse before.\nG. Okafor"),
                J(0, 2, "privy", "The privy and coal store", "Rear of 22 Nether Wallop Lane", "Miss Dunmore", 130, 2.5f, 8f, 14f, 0, "teapot", "the pigeon loft",
                    "Outside lavatory, brick, with coal store attached.\nThe pigeons next door are racing on Friday.",
                    "Mother always said it would see her out, and it did. Thank you for finding her teapot. I shall not ask where.\nE. Dunmore",
                    "The pigeons have learned to land on your crane. The neighbour says it has done wonders for their times.\nE. Dunmore"),
                J(0, 3, "garage", "The double garage", "31 Nether Wallop Lane", "The Pargeters, both of them", 260, 6.4f, 9f, 16f, 0, "rocking_horse", "the tree",
                    "Hers on the left, his on the right, not speaking.\nThe apple tree belongs to both of them.",
                    "We have not got a wall to argue across, so we had a sandwich under the tree. It was all right. We are trying again on Sunday.\nJ. and M. Pargeter",
                    "It took so long that we both came out to complain about you, and have not really stopped talking since.\nJ. and M. Pargeter"),

                // ---- 1. Tanner's Row ----
                J(1, 0, "endhouse", "Number 1, the end house", "1 Tanner's Row", "Estate of Mrs Ivy Lomax", 480, 10f, 8f, 16f, 2, "piano", "the cat's window",
                    "End of the terrace, so there is only one side to it.\nThere is a cat in the back window. It is not for moving.",
                    "The cat has been told. It is still in the window, and the window is still there, which seems to be all it wanted.\nDuty solicitor, for the estate",
                    "The estate notes the delay. The cat does not appear to have noticed any of it.\nDuty solicitor, for the estate"),
                J(1, 1, "cornershop", "The corner shop", "17 Tanner's Row", "Mr and Mrs Desai", 640, 12.4f, 8.5f, 16.5f, 3, "gramophone", "the phone box",
                    "Shop below, three generations above.\nThe phone box still works. Somebody still uses it.",
                    "We counted the till for the last time and it was four pence over. In thirty one years it was never over. Please have an ice lolly.\nR. Desai",
                    "People kept coming in to ask if we were shut. Best week we have had since the bread strike.\nR. Desai"),
                J(1, 2, "twodown", "The two up, two down", "5 and 6 Tanner's Row", "Tanner's Row Residents", 820, 14.7f, 9f, 17f, 2, "sewing_machine", "the flower bed",
                    "A pair, side by side and joined at the chimney.\nTake one and the other will want to come too.",
                    "Number 5 always said number 6 was holding them up. The surveyor says it was the other way about. We have not told number 5.\nResidents' Committee",
                    "The Committee passed a motion of concern on Friday and a motion of thanks on Wednesday. Minutes enclosed.\nResidents' Committee"),
                J(1, 3, "chapel", "The chapel hall", "Tanner's Row, by the steps", "Reverend Tull", 1050, 22f, 9f, 17.5f, 1, "bell_brass", "the weathervane",
                    "Pitched roof, long windows, bad acoustics.\nThe weathervane is promised to somebody.",
                    "I had prepared some words, and then the roof went down so gently that I sat on the wall and did not say them.\nA. Tull",
                    "We held Sunday service in the car park and had to borrow chairs. I may be asking you to be late more often.\nA. Tull"),
                J(1, 4, "row", "The whole row", "8 to 18 Tanner's Row, there is no 14", "The Council, per Mr Pell", 1600, 40.7f, 10f, 18f, 2, "grandfather_clock", "the tree",
                    "Five houses, and a gap where a bomb took the sixth in 1941.\nTwo timbers in the gap hold the halves apart. They have been at it ever since.",
                    "I have ticked every box on the form. I have never ticked every box on the form.\nD. Pell, Structures",
                    "I extended the notice, then I extended the extension. The form has a box for that. I drew it myself.\nD. Pell, Structures"),

                // ---- 2. Saltby-on-Sea ----
                J(2, 0, "kiosk", "The ice cream kiosk", "The Prom, Saltby-on-Sea", "Luca at Bertorelli's", 2700, 2.7f, 10f, 17f, 0, "birdcage", "the bench",
                    "Small, pink and structurally a wafer.\nThe bench is where my nonna met my nonno. No pressure.",
                    "You knocked down my kiosk and the whole beach bought a cornet to watch. I am ordering a bigger kiosk.\nLuca",
                    "Five days for one kiosk. I sold out of everything but pistachio. Come back any time.\nLuca"),
                J(2, 1, "arcade", "The penny arcade", "14 The Prom", "Winnie Sparks, prop.", 3600, 37.3f, 10f, 18f, 4, "jukebox", "the phone box",
                    "The machines have been emptied. Most of them.\nIf it plays a tune, that is only the change moving.",
                    "Forty years I told people the penny falls were about to go. Lovely to finally be right.\nWinnie Sparks",
                    "I ran a book on what day it would come down. You have made a widow in Cromer very happy.\nWinnie Sparks"),
                J(2, 2, "boarding", "The boarding house", "Sea View, 3 Marine Terrace", "Mrs Ruddock", 4600, 21.4f, 10.5f, 18f, 4, "ships_wheel", "the cat's window",
                    "Four floors, one bathroom, no visitors after nine.\nThe cat came with the building and stays with the window.",
                    "I locked the front door out of habit, and then there was not a building behind it. I put the key through your letterbox.\nV. Ruddock",
                    "Checkout is at ten. You were still in my dining room the following Wednesday. I have waived the charge.\nV. Ruddock"),
                J(2, 3, "lido", "The lido", "The Lower Prom", "Saltby Bathing Club", 5800, 53.1f, 11f, 19f, 0, "diving_helmet", "the memorial clock",
                    "White concrete, blue tiles, very cold water.\nThe clock on the front is the swimmers'. It runs slow on purpose.",
                    "We swam in the sea instead, all eighteen of us. It is the same water, only there is more of it.\nSaltby Bathing Club",
                    "The clock says you finished on Friday. The clock is wrong, but it is our clock and we will stand by it.\nSaltby Bathing Club"),
                J(2, 4, "grand", "The Grand Hotel", "1 The Esplanade", "Mr Aurelio Finch, last guest", 9200, 127f, 12f, 20f, 4, "chandelier", "the bench",
                    "Five floors, a dome, and a ballroom underneath on four marble legs.\nMr Finch has checked out. He would like to watch from the bench.",
                    "I danced in that ballroom on the ninth of June 1958, and I have paid for the room ever since. Thank you for the last dance.\nA. Finch",
                    "I was glad of the extra days. One gets used to a view, even of a thing going.\nA. Finch"),

                // ---- 3. Cold Ash Works ----
                J(3, 0, "gatehouse", "The gatehouse", "Gate 1, Cold Ash Works", "Works Manager (acting)", 14500, 21.2f, 13f, 18.5f, 5, "time_clock", "the bus shelter",
                    "Everybody who ever worked here clocked in at this window.\nThe bus still stops outside, twice a day, for nobody.",
                    "Two men got off the bus this morning in their old overalls. They stood where the gate was and then went for breakfast.\nActing Works Manager",
                    "I was only meant to be acting until Friday. You have given me the longest career of anyone here.\nActing Works Manager"),
                J(3, 1, "chimney", "The brick chimney", "Boiler Yard, Cold Ash Works", "Works Manager (still acting)", 19500, 57.9f, 13f, 19f, 1, "telescope", "the statue",
                    "Thirty odd metres and it only has to go one way.\nPreferably not towards the founder.",
                    "My granddad laid the top course and wrote his name up there, where nobody would see. You sent us the brick. We did not know what to say, so here is a cake.\nThe Hallams",
                    "It was on every postcard. We had an extra week to look up. Thank you for that.\nThe Hallams"),
                J(3, 2, "bunker", "The coal bunker", "North Siding, Cold Ash Works", "Cold Ash Signal Club", 25500, 138f, 14f, 19.5f, 5, "safe", "the bench",
                    "Two hoppers on concrete legs, still full. Nobody ever came for the coal.\nThink about what the weight wants to do, and then help it.",
                    "It was designed to hold up a winter's worth of coal, and it did, until you had a word with its legs. We sold a great many tickets.\nSignal Club",
                    "The bunker held out a full week. We gave it a round of applause and then we gave you one.\nSignal Club"),
                J(3, 3, "turbine", "The turbine hall", "Cold Ash Works", "Night Shift, retired", 32500, 151f, 14.5f, 20f, 1, "portrait", "the memorial clock",
                    "A cathedral with a crane in it. Steel frame, glass roof.\nNumber 3 set still turns if you are kind to it.",
                    "We could feel that hum in our teeth for thirty years. Last night was the first quiet one. My wife says I snore.\nR. Askew, night shift",
                    "You worked late. We approve of working late.\nR. Askew, night shift"),
                J(3, 4, "cooling", "The cooling tower", "Cold Ash Works", "The whole town, by petition", 48000, 91f, 15f, 20.5f, 5, "carousel_horse", "the tree",
                    "Everybody can see it from their bed.\nThey are bringing blankets and flasks. Do not hurry it.",
                    "We all shouted when it went, and then nobody said anything, and then a child asked what was behind it. It was a hill. We have a hill.\nCold Ash",
                    "On the Friday it was still there and we all went home a bit pleased. On the day it went, we were ready.\nCold Ash"),

                // ---- 4. The City ----
                J(4, 0, "carpark", "The multi-storey car park", "Level 0, Orchard Street", "Citywide Parking", 78000, 175f, 16f, 20.5f, 3, "neon_sign", "the tree",
                    "Six levels of concrete and one abandoned Volvo.\nThere was an orchard here. One tree did not get the letter.",
                    "Your ticket has been validated. The tree has been given a parking space, which it is already in.\nCitywide Parking",
                    "You have been on site for longer than two hours. We have decided, as a gesture, to let it go.\nCitywide Parking"),
                J(4, 1, "bank", "The bank", "1 Threadgold Street", "Threadgold and Sons", 104000, 125f, 16f, 21f, 6, "safe", "the statue",
                    "Marble on the front, steel at the back.\nThe vault is empty. We would say that, though.",
                    "We enclose your fee, less nothing, which was an effort for us. The statue of the founder now looks at a very nice bit of sky.\nThreadgold and Sons",
                    "We charged ourselves interest on the delay. It is the first time we have seen what that is like.\nThreadgold and Sons"),
                J(4, 2, "office", "The office block", "Exchange House, Mill Street", "Facilities", 132000, 156f, 17f, 21f, 3, "trophy", "the bus shelter",
                    "Nine floors of beige. Everyone works from home now.\nPlease return any mugs.",
                    "Eleven hundred people worked here, and the only thing anybody asked for was the plant from the fourth floor. Thank you for finding the plant.\nFacilities",
                    "We scheduled a meeting about the overrun. Nobody could find the building to have it in.\nFacilities"),
                J(4, 3, "signhotel", "The Hotel Astoria", "40 Lantern Street", "The night porter", 168000, 202f, 18f, 21f, 6, "neon_sign", "the phone box",
                    "Red sign on the roof, with the T gone since spring.\nThe sign stays lit until it cannot.",
                    "I turned the sign off myself, from the pavement, with the switch in my hand and nothing on the other end. Then the street put its own lamps on. They had been there all along.\nThe night porter",
                    "Guests kept asking for a room with a view of the crane. I put the rates up.\nThe night porter"),
                J(4, 4, "meridian", "Meridian Tower", "1 Meridian Square", "The Meridian Trust", 300000, 755f, 16.5f, 21f, 6, "grandfather_clock", "the memorial clock",
                    "A hundred and ten metres. The crane goes up with you, a bit each day.\nCut it all week. On Friday it goes at once.",
                    "At four minutes past five the whole city stopped and looked at the same thing. Then it got a good deal more sky. We have had letters, mostly from people who had forgotten about sunsets.\nThe Meridian Trust",
                    "It did not go on the Friday. People brought chairs and stayed. By the time it went they all knew each other.\nThe Meridian Trust"),

                // ---- 5. The yard ----
                J(5, 0, "yard", "Our own yard", "Halloran & Daughter, Canal Side", "Dad", 300000, 32.3f, 16.5f, 20.5f, 0, "weathervane", "the bench",
                    "Lease is up. The new owners want it flat.\nUse everything. Leave my bench.",
                    "Forty one years, and it took you less than a week. I timed it. I have never been so proud of a flat bit of ground.\nDad",
                    "You were slow on purpose. I know, because I would have been.\nDad"),
            };
        }

        public static List<TownDef> Towns() => new List<TownDef>
        {
            new TownDef { Act = 0, Name = "Nether Wallop Lane", Line = "Sheds, back gardens and people with opinions about leeks.", Postmark = "NETHER WALLOP", Jobs = new[] { "shed", "greenhouse", "privy", "garage" } },
            new TownDef { Act = 1, Name = "Tanner's Row", Line = "A brick terrace that has been wet since 1911.", Postmark = "TANNER'S ROW", Jobs = new[] { "endhouse", "cornershop", "twodown", "chapel", "row" } },
            new TownDef { Act = 2, Name = "Saltby-on-Sea", Line = "Faded paint, fresh chips, and a hotel nobody can heat.", Postmark = "SALTBY-ON-SEA", Jobs = new[] { "kiosk", "arcade", "boarding", "lido", "grand" } },
            new TownDef { Act = 3, Name = "Cold Ash Works", Line = "It kept the lights on for sixty years. Now it is in the way of the view.", Postmark = "COLD ASH", Jobs = new[] { "gatehouse", "chimney", "bunker", "turbine", "cooling" } },
            new TownDef { Act = 4, Name = "The City", Line = "Everything is tall and nobody has said good morning.", Postmark = "CITY CENTRAL", Jobs = new[] { "carpark", "bank", "office", "signhotel", "meridian" } },
            new TownDef { Act = 5, Name = "The yard", Line = "Home. It has to be down by Friday.", Postmark = "CANAL SIDE", Jobs = new[] { "yard" } },
        };

        public static List<MeltDef> Melts() => new List<MeltDef>
        {
            new MeltDef { Part = Station.Ball, Name = "Melt the ball", Line = "Every ball from now on comes one size up, with spikes already in it." },
            new MeltDef { Part = Station.Chain, Name = "Melt the chain", Line = "Every crane from now on has a winch, twice as quick, and a chain that saws." },
            new MeltDef { Part = Station.Engine, Name = "Melt the engine", Line = "The flywheel is always turning, and the tracks start one engine ahead." },
            new MeltDef { Part = Station.Boom, Name = "Melt the boom", Line = "Every crane starts a section taller than it should be." },
            new MeltDef { Part = Station.Crew, Name = "Melt the kettle", Line = "It was the crew hut's. Kev gets good at the lever, for good, and there is always one more broom." },
            new MeltDef { Part = Station.Sorting, Name = "Melt a skip", Line = "All the other skips behave themselves: everything Sorting adds is doubled." },
        };
    }
}
