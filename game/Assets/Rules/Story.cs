// The voice. Short cards, each shown once, when the moment is right. Nobody explains the plot.
using System;
using System.Collections.Generic;

namespace DBF.Rules
{
    public sealed class StoryBeat
    {
        public string Id = "", Moment = "", From = "", Text = "", Prop = "";
        public int Town = -1;                       // only in this town; -1 = any
        public string Job = "";                     // only while this is the current job
        public Func<GameRules, bool> When;
    }

    public static partial class StoryBook
    {
        const string Maureen = "Maureen, on the radio", Kev = "Kev", Pell = "Mr Pell, the council", Dad = "Dad, on the back of a betting slip";

        static StoryBeat B(string id, string moment, string from, string text, string prop = "", int town = -1, string job = "", Func<GameRules, bool> when = null)
            => new StoryBeat { Id = id, Moment = moment, From = from, Text = text, Prop = prop, Town = town, Job = job, When = when };

        /// In order of preference: the first unseen one that fits is shown.
        public static List<StoryBeat> Build() { var l = new List<StoryBeat>(Weeks()); l.AddRange(Main()); l.AddRange(Quiet()); return l; }
        static List<StoryBeat> Main() => new List<StoryBeat>
        {
            // ================================================ 0. Nether Wallop Lane
            B("t0_start", "start", Maureen, "Morning. One shed, one crane, one ball. Rock it till it wants to go, then let it. Over.", "radio", 0, "shed"),
            B("t0_first_dusk", "dusk", Maureen, "Your dad rang to ask how it went. I said fine. He asked how fine. I said ring her yourself. He said he did not want to make a fuss.", "radio", 0, when: r => r.S.Shifts >= 1),
            B("t0_yard", "yard", Maureen, "That is the yard. Everything in it is for sale to you, because everything in it is ours and somebody has to keep the books. Tap a bench.", "mug", 0),
            B("t0_kev", "start", Kev, "Hello. I'm Kev. Your aunt says I'm to do whatever you say, and also not to touch anything. So which.", "hi_vis", 0, "greenhouse"),
            B("t0_goose", "yard", Maureen, "The goose came with the lease. Her name is Barbara. She is not staff. Do not let her tell you she is staff.", "goose", 0, when: r => r.S.JobsDone >= 1),
            B("t0_dad1", "start", Dad, "2.40 Kempton, Slow Kettle, each way.\n\nOther side: a line, seven inches long. Under it he has written \"7 m, level\".", "betting_slip", 0, "privy"),
            B("t0_pell", "yard", Pell, "I am Pell, from Structures. I will be observing. If at any time you see me with my hand over my eyes, please carry on.", "clipboard", 0, when: r => r.S.JobsDone >= 2),
            B("t0_sheet", "start", Maureen, "Mr and Mrs Pargeter have each rung to say the other one's half should go first. I have told them both yes.", "radio", 0, "garage"),
            B("t0_kev2", "dusk", Kev, "I found a gnome in a wheelbarrow. I've put him on the shelf facing out, so he can see what we do for a living.", "gnome", 0, when: r => r.S.Keepsakes.Contains("gnome")),
            B("t0_shelf", "yard", Maureen, "I have cleared a shelf for the things that turn up. People leave the one thing they cannot carry, and then they ring me about it for years.", "shelf", 0, when: r => r.S.Keepsakes.Count >= 2),
            B("move0", "move", Maureen, "Tanner's Row want us for a month. The old crane will not make the hill, so it is scrap, all but one piece. Pick the piece. Your dad always picked the kettle.", "mug", 0),

            // ================================================ 1. Tanner's Row
            B("t1_start", "start", Maureen, "Tanner's Row. It rains here even when it is not raining. Mind the end house, there is a cat in the window and I have been told it is staying.", "radio", 1, "endhouse"),
            B("t1_piano", "dusk", "A letter, no stamp", "You will have found the piano. Mrs Lomax taught the whole street on it, a penny a go. They built the back wall after it went in, so it could never come out. Middle C sticks. Please do not mend it.\nOne of the pennies", "piano", 1, when: r => r.S.Keepsakes.Contains("piano")),
            B("t1_kev_cat", "yard", Kev, "I said good morning to the cat and it looked at me like I'd parked in its space.", "cat_window", 1, when: r => r.S.JobsDone >= 5),
            B("t1_pell1", "start", Pell, "Notice to H. & Daughter. Please confirm that the dust is only dust. Also please thank Miss M. Halloran for the flask. It was still hot at four o'clock.", "clipboard", 1, "cornershop"),
            B("t1_dad2", "yard", Dad, "3.15 Uttoxeter, Damp Vicar, to win.\n\nOther side: a square with a cross in it. \"Window. Low enough for a cat.\"", "betting_slip", 1, when: r => r.S.JobsDone >= 6),
            B("t1_maureen_dad", "dusk", Maureen, "Did he tell you he was a bricklayer? He put up half of Tanner's Row extensions before you were born. Then he took a job knocking one down, to be funny, and it paid better.", "radio", 1, when: r => r.S.JobsDone >= 6),
            B("t1_two", "start", Maureen, "Numbers 5 and 6. The two families have not spoken since the Coronation, and they share a chimney. There is a lesson in there. Take the chimney first.", "radio", 1, "twodown"),
            B("t1_goose_job", "yard", "Barbara", "(There is a large wet footprint on the time sheet. It covers Monday to Friday.)", "goose", 1, when: r => r.Has("goose")),
            B("t1_chapel", "start", "Reverend Tull", "I have been asked whether it hurts to see it go. It let in water on every bride since 1954. I will miss it, and I will be dry.", "bell_brass", 1, "chapel"),
            B("t1_vane", "dusk", Maureen, "The Reverend says the weathervane is promised to you. I asked who by. He said by your dad, in 1983, when he put it up there.", "weathervane", 1, when: r => r.S.JobsDone >= 8),
            B("t1_kev_piano", "yard", Kev, "I played the piano. I only know the one song. Barbara left halfway through, but she left dancing.", "piano", 1, when: r => r.S.JobsDone >= 7 && r.S.Keepsakes.Contains("piano")),
            B("t1_row", "start", Pell, "This is the big one, so I have brought a chair. I have measured where the dust will stop and put the chair one yard behind that.", "clipboard", 1, "row"),
            B("t1_row_mid", "yard", Maureen, "Half the street has been in for a brick. I gave them one each. It is not theft if you write it down.", "brick_stack", 1, "row", r => r.S.JobDown > 0.2f),
            B("move1", "move", Maureen, "Saltby-on-Sea next. Bring a coat, and do not let Kev have the sprats. Which bit of her are we keeping?", "mug", 1),

            // ================================================ 2. Saltby
            B("t2_start", "start", Maureen, "Can you smell that? That is either the sea or the van. Little pink kiosk first. Try to look sorry, he has made you a cornet.", "radio", 2, "kiosk"),
            B("t2_kev_sea", "dusk", Kev, "I went in up to the knees. It's cold and it's massive and nobody's knocked it down yet. I respect it.", "hi_vis", 2, when: r => r.S.Shifts > 20),
            B("t2_bird", "yard", "A note tied to a birdcage", "The budgie's name was Gerald, and he lived to be nineteen. He could do the shipping forecast. If you ever have a porch, he would have liked a porch.", "birdcage", 2, when: r => r.S.Keepsakes.Contains("birdcage")),
            B("t2_arcade", "start", "Winnie Sparks", "Mind the penny falls on your way past, love. They have been about to go since 1971.", "arcade", 2, "arcade"),
            B("t2_pell2", "yard", Pell, "Second notice. The dust remains dust. I happened to be passing the cafe and bought two teas by mistake. If Miss Halloran is free I am on the wall opposite.", "clipboard", 2, when: r => r.S.JobsDone >= 11),
            B("t2_dad3", "start", Dad, "4.05 Redcar, Mostly Ladder, each way.\n\nOther side: a triangle, and a small box on top of it. \"Not too steep. Leave room for smoke.\"", "betting_slip", 2, "boarding"),
            B("t2_ruddock", "dusk", "Mrs Ruddock", "There is a ship's wheel in the attic. A captain left it for his bill in 1949 and said he would be back Thursday. I have kept his room. You may as well have his wheel.", "ships_wheel", 2, when: r => r.S.Keepsakes.Contains("ships_wheel")),
            B("t2_lamp", "yard", Maureen, "Your mum had a lamp in the front window of every place we rented. It was so your dad could find the right house. They all looked the same, he said, except for that.", "floor_lamp", 2, when: r => r.S.JobsDone >= 12),
            B("t2_lido", "start", "Saltby Bathing Club", "We shall be swimming until you start. We shall also be swimming after you start, but further out.", "diving_helmet", 2, "lido"),
            B("t2_kev_helmet", "yard", Kev, "Tried the diving helmet on. Couldn't get it off. Went to the chip shop like that. Nobody said a word, that's how you know it's the seaside.", "diving_helmet", 2, when: r => r.S.Keepsakes.Contains("diving_helmet")),
            B("t2_grand", "start", "Mr Finch, on the bench", "Good morning. Do not mind me. Ground floor, under the dome, between the pillars. That was the band. You will know when you get to it. The floor is sprung.", "chandelier", 2, "grand"),
            B("t2_grand_mid", "yard", Maureen, "Mr Finch has been on that bench since seven. I took him a blanket. He was humming, so I did not stop.", "bench", 2, "grand", r => r.S.JobDown > 0.25f),
            B("t2_grand_late", "yard", "Mr Finch, on the bench", "Her name was Dorothy, and she led. I have told everybody for years that I did.", "bench", 2, "grand", r => r.S.JobDown > 0.55f),
            B("move2", "move", Maureen, "Cold Ash. Big, cold and full of ash, so somebody was having an honest day. You know how this goes by now. One piece comes with us.", "mug", 2),

            // ================================================ 3. Cold Ash
            B("t3_start", "start", Maureen, "Power station. The power is off. I have asked three separate men, and then I licked a finger and checked. Go on.", "radio", 3, "gatehouse"),
            B("t3_clock", "dusk", Kev, "The time clock still works. I clocked in. It says I'm thirty eight years late.", "time_clock", 3, when: r => r.S.Keepsakes.Contains("time_clock")),
            B("t3_ticket", "yard", Kev, "Got my ticket. Laminated and everything. Your dad shook my hand and then checked if I'd left the crane on. I had.", "hi_vis", 3, when: r => r.Has("kev2")),
            B("t3_chimney", "start", "The Hallams", "Granddad laid the top course by himself, in a wind, in 1931. If you happen to find a brick with a name on it we would take it off your hands.", "brick_stack", 3, "chimney"),
            B("t3_dad4", "yard", Dad, "1.50 Wetherby, Quiet Hinges, to win.\n\nOther side: a tall box, off to the left. \"Door. Opens in. She always has her hands full.\"", "betting_slip", 3, when: r => r.S.JobsDone >= 16),
            B("t3_pell3", "yard", Pell, "Third notice. I have run out of things to give notice of. Would Miss Halloran care for the pictures on Thursday. This is not a structural matter.", "clipboard", 3, when: r => r.S.JobsDone >= 16),
            B("t3_maureen_pell", "dusk", Maureen, "It was a film about a bridge. He gripped my hand through the whole of the second half. The bridge was fine.", "radio", 3, when: r => r.S.JobsDone >= 17 && r.S.StorySeen.Contains("t3_pell3")),
            B("t3_bunker", "start", "Signal Club", "Our members have voted seven to six that it cannot be done. The six have asked for a better view.", "safe", 3, "bunker"),
            B("t3_safe", "yard", Maureen, "Kev got the safe open. One sandwich, wrapped, and a note saying \"Do not eat, Colin.\" So Colin did not.", "safe", 3, when: r => r.S.Keepsakes.Contains("safe")),
            B("t3_turbine", "start", "R. Askew, night shift", "Put your palm flat on the frame before you start. Go on, nobody is looking. That is what it did, all night, every night, so that you could find your slippers.", "turbine", 3, "turbine"),
            B("t3_dad_visit", "yard", Maureen, "Your dad came down today and stood at the fence. I said go in and see her. He said no, she is busy, and look at that. Then he said it again. Look at that.", "radio", 3, when: r => r.S.JobsDone >= 18),
            B("t3_cooling", "start", Maureen, "They have closed the school so the children can see. I have done four hundred sandwiches. Whatever you do, do it to the bottom and let the top find out.", "radio", 3, "cooling"),
            B("t3_cool_mid", "yard", "A child, in crayon", "Dear crane. I can see you from my bed. Please leave the hill.", "crayon_note", 3, "cooling", r => r.S.JobDown > 0.2f),
            B("move3", "move", Maureen, "The City. They rang us. I made them hold, on principle. Choose a piece, love. There are not many left to choose.", "mug", 3),

            // ================================================ 4. The City
            B("t4_start", "start", Maureen, "Nobody here says good morning. I have said it to nine people. The tenth one was a bollard.", "radio", 4, "carpark"),
            B("t4_volvo", "dusk", Kev, "The Volvo on level four started first time. There's a ticket on it for eleven thousand pounds. I've turned it off and walked away.", "hi_vis", 4, when: r => r.S.JobsDone >= 20),
            B("t4_lease", "yard", Maureen, "A letter came about the yard. The lease is up at the end of the year and there is a new owner. I have put it behind the clock. I will bring it out when you are less busy.", "letter", 4, when: r => r.S.JobsDone >= 20),
            B("t4_bank", "start", "Threadgold and Sons", "We would remind you that this building has never been broken into. We appreciate how that sounds.", "safe", 4, "bank"),
            B("t4_dad5", "yard", Dad, "5.20 Newbury, Someone's Daughter, on the nose.\n\nOther side: a very small bench beside a very big tree. \"Both already grown.\"", "betting_slip", 4, when: r => r.S.JobsDone >= 21),
            B("t4_office", "start", Kev, "There's a poster on the fourth floor of a kitten on a branch saying hang in there. I took it down. Felt wrong to leave it up.", "plant", 4, "office"),
            B("t4_pell4", "yard", Pell, "I find I have stopped covering my eyes. I am not sure when. I believe it was the lido.", "clipboard", 4, when: r => r.S.JobsDone >= 22),
            B("t4_sign", "start", "The night porter", "The roof says AS ORIA. I have had guests from abroad who thought that was the name, and wrote very kindly about it.", "neon_sign", 4, "signhotel"),
            B("t4_ground", "yard", Maureen, "I have read you the lease. They want it flat, all of it: the shed, the hut, my office with the good kettle. I said we know a firm.", "letter", 4, when: r => r.S.JobsDone >= 23),
            B("t4_meridian", "start", Maureen, "A hundred and ten metres, love. Your dad has brought a deckchair. Do it like the shed. It is only a tall shed.", "radio", 4, "meridian"),
            B("t4_mer_mid", "yard", "From a window, floor 61, next door", "We have all stopped pretending to work. Could you wave.", "paper", 4, "meridian", r => r.S.Today >= Day.Wednesday),
            B("t4_mer_thu", "start", Dad, "No race today.\n\nOther side, small: \"Tomorrow then. I will not say good luck. I never said it for the shed.\"", "betting_slip", 4, "meridian", r => r.S.Today >= Day.Friday),
            B("move4", "move", Maureen, "That is the last town. The last job is ours. Bring her home, and pick one more piece, because she is coming down with the rest of it.", "mug", 4),

            // ================================================ 5. The yard
            B("t5_start", "start", Maureen, "Well. Here we are. I have moved the kettle on to the wall and I am sitting next to it. Mr Pell has brought cake. Use everything, love.", "mug", 5, "yard"),
            B("t5_kev", "yard", Kev, "I took the sign down before you got to it. Halloran and Daughter. It's older than you are, did you know that? The date's on the back. He had it painted before you were born.", "sign", 5, when: r => r.S.JobsDone >= 24),
            B("t5_barbara", "yard", "Barbara", "(The goose has moved everything she owns to the bench. It is one glove.)", "goose", 5, when: r => r.S.JobDown > 0.15f),
            B("t5_shelf", "start", Maureen, "I have wrapped the shelf in newspaper, all of it. The clock is still going. You can hear it through the sports pages.", "shelf", 5, when: r => r.S.JobDown > 0.05f),
            B("t5_flat", "dusk", Maureen, "Flat as a plate. I went to ring the new owner to say so, and I looked at the name on the deed. It is your name. He bought it on a horse, in September, at forty to one.\nThe horse was called Down by Friday.", "letter", 5, when: r => r.FinaleReady),

            // ================================================ the last one
            B("fin_slips", "finale", Maureen, "I put his betting slips in order, then I turned them over and pushed them together. It is a house. He has been drawing you a house since Kempton.", "betting_slip"),
            B("fin_card", "finale", "The job sheet", "One house. Small. Hook, not ball.\nIt has to be up by Friday.", "job_sheet"),
            B("fin_dad", "finale", "Dad, in person", "I have put up a lot of walls, and you have knocked down most of them. This one I would like you to leave.", "bench"),
            B("credits_1", "credits", "Halloran & Daughter", Credits, "weathervane"),

            // ================================================ after
            B("over_1", "start", Maureen, "I know you said that was the last one. There is a man on the phone about a hotel. I told him you would think about it. The van is running.", "radio", when: r => r.S.Finished),
            B("over_2", "yard", Kev, "Your dad's in the window with the cat. Neither of them's moved since breakfast. I think that's what it's for.", "cat_window", when: r => r.S.Finished && r.S.OvertimeLevel >= 1),
            B("over_3", "yard", Pell, "Final notice. We have set a date. It is a Friday. Miss Halloran says if I am late it changes Monday.", "clipboard", when: r => r.S.Finished && r.S.OvertimeLevel >= 2),
            B("over_4", "dusk", "One of the pennies", "I came to see the piano. The cat let me sit down. Middle C still sticks. Thank you.", "piano", when: r => r.S.Finished && r.S.OvertimeLevel >= 3),

            // ================================================ whenever it fits
            B("late_1", "late", Maureen, "It is Friday night and it is still up. Nobody has died. I will ring the client and say it is resting.", "radio"),
            B("late_2", "late", Pell, "The deadline has passed. I have looked at the regulations, and what happens next is Monday.", "clipboard"),
            B("late_3", "late", Kev, "I told people at the pub it'd be down by Friday. They asked which Friday, and I realised nobody's ever said.", "hi_vis"),
            B("late_4", "late", Maureen, "Late again, and the client has sent biscuits. I do not understand people, but I have had two.", "mug"),
            B("late_5", "late", Dad, "Buildings are patient. It is only calendars that get in a state.", "betting_slip"),
            B("late_6", "late", "The building", "(It creaks. It sounds a little smug.)", ""),

            B("any_combo", "dusk", Kev, "That last one. All of it, in one go. I forgot to breathe in. I'm still a bit behind.", "hi_vis", when: r => r.LastTally != null && r.LastTally.Combo > r.LastTally.Rubble * 0.6 && r.S.Shifts > 3),
            B("any_kept", "dusk", Pell, "I went to look at the thing you left standing. It has a building's worth of sky round it. I had a sit down.", "bench", when: r => r.S.KeptThings.Count >= 4),
            B("any_early", "dusk", Maureen, "Down with days to spare. I have told the client you agonised over it.", "radio", when: r => r.S.JobsOnTime >= 6),
            B("any_second", "yard", Kev, "Two balls. I asked your aunt if that was allowed, and she said allowed by who.", "ball_iron", when: r => r.Has("second")),
            B("any_bungee", "yard", Kev, "I had a go on the bungee when you were at lunch. I'm fine. I can see behind me now.", "bungee", when: r => r.Has("bungee")),
            B("any_bar", "yard", Maureen, "A rigid bar. Your dad says it is cheating. He had one from 1979 to 1996.", "rigid_bar", when: r => r.Has("bar")),
            B("any_wreckpiano", "yard", Maureen, "To be clear, that is not Mrs Lomax's piano on the hook. That one is from a pub, and it had it coming.", "ball_piano", when: r => r.Has("piano")),
            B("any_bell", "yard", "Reverend Tull", "I hear our old bell is back in work. It was always flat. I expect that helps.", "ball_bell", when: r => r.Has("bell")),
            B("any_furnace", "yard", Pell, "I understand the ball is now on fire on purpose. I have amended the form.", "ball_furnace", when: r => r.Has("furnace")),
            B("any_magnet", "yard", Kev, "Don't bring the van near the new ball. I'm just saying what I wish somebody had said to me.", "ball_magnet", when: r => r.Has("magnet")),
            B("any_dynamite", "yard", Maureen, "Dynamite. I have put it in the fridge, behind the milk, with a note on it saying it is not milk.", "dynamite", when: r => r.Has("dyn1")),
            B("any_mattress", "yard", Kev, "It's my mattress. It's all right, I sleep better knowing it's helping.", "mattress", when: r => r.Has("mattress")),
            B("any_urn", "yard", Maureen, "The urn does forty cups. There are four of us and a goose. It has never once been full at three o'clock.", "tea_urn", when: r => r.Has("urn")),
            B("any_photo", "yard", "The photographer", "I used to do weddings. This is the same, only everybody means it.", "camera", when: r => r.Has("photo")),
            B("any_auction", "yard", "The man with the loupe", "I have valued your shelf. Several pieces are very good. The gnome is priceless, by which I mean I could not find a price.", "gavel", when: r => r.Has("auction")),
            B("any_hundred", "yard", Maureen, "I added it up. You have knocked down a thousand tonnes. I also added up the biscuits. It is closer than you would think.", "mug", when: r => r.S.TonnesEver >= 1000),
        };

        public const string Credits =
            "DOWN BY FRIDAY\n\n" +
            "The daughter: you\n" +
            "On the radio: Maureen Halloran\n" +
            "On the lever: Kev\n" +
            "On the bench: Dad\n" +
            "On behalf of the council: D. Pell, who had a lovely time\n" +
            "In charge: Barbara\n\n" +
            "No geese were managed in the making of this game.\n\n" +
            "Code, models, light and sound made with Claude.\n" +
            "Everything you see was built in bloodshot before it was knocked down in Unity.\n\n" +
            "For everybody who left one thing behind because it would not fit through the door.\n\n" +
            "The kettle is on. Come round any time.\n" +
            "It is the one with the lamp in the window.";
    }

    public sealed partial class GameRules
    {
        readonly List<StoryBeat> beats = StoryBook.Build();
        public int StoryCount => beats.Count + jobs.Count * 2;

        /// What to show at this moment, or null for nothing. Marked as seen when returned. Ask once per moment and the pace stays calm; ask until null and you get everything that is due.
        public StoryCard NextStory(string moment)
        {
            // the letter from whoever lived there comes first
            if (moment == "dusk" && lastJobDone && LastJob != null && S.Finished && LastJob.Id == "overtime")
            {
                lastJobDone = false; toldShift = S.Shifts; return new StoryCard { Id = "letter_overtime", From = LastJob.Client, Text = lastOnTime ? LastJob.DoneNote : LastJob.LateNote, Prop = "letter" };
            }
            if (moment == "dusk" && lastJobDone && LastJob != null && !S.Finished)
            {
                lastJobDone = false; string id = "letter_" + LastJob.Id;
                if (!S.StorySeen.Contains(id)) { S.StorySeen.Add(id); toldShift = S.Shifts; return new StoryCard { Id = id, From = LastJob.Client, Text = lastOnTime ? LastJob.DoneNote : LastJob.LateNote, Prop = "letter" }; }
            }
            // one card per moment of the day, one late card per job: the pace of a radio, not of a lecture
            if (moment == "start" || moment == "dusk" || moment == "yard") { string key = moment + S.Shifts; if (toldKey.Contains(key)) return null; }
            else if (moment == "late" && lateFor == S.JobsDone) return null;
            // an evening that has already had its card keeps the small talk for a quieter one; only news about the job itself still comes
            bool full = (moment == "yard" || moment == "dusk") && toldShift == S.Shifts;
            var cur = CurrentJob;
            foreach (var b in beats)
            {
                if (b.Moment != moment || S.StorySeen.Contains(b.Id)) continue;
                if (b.Town >= 0 && (b.Town != S.Town || S.Finished) || b.Job != "" && (cur.Id != b.Job || TownDone)) continue;
                if (full && b.Job == "" && b.Id != "t0_yard" && b.Id != "t5_flat") continue;
                if (b.When != null && !b.When(this)) continue;
                S.StorySeen.Add(b.Id); if (toldKey.Count > 12) toldKey.Clear(); toldKey.Add(moment + S.Shifts); if (moment == "dusk" || moment == "yard") toldShift = S.Shifts; if (moment == "late") lateFor = S.JobsDone;
                return new StoryCard { Id = b.Id, From = b.From, Text = b.Text, Prop = b.Prop };
            }
            return null;
        }
        readonly HashSet<string> toldKey = new HashSet<string>(); int lateFor = -1, toldShift = -1;
        public string CreditsText => StoryBook.Credits;

        /// One dry line when something turns up in the rubble.
        public string FoundLine(short prop)
        {
            if (prop < 0 || prop >= DBF.Sim.Props.All.Length) return "";
            switch (DBF.Sim.Props.All[prop].Name)
            {
                case "piano": return "A piano. It landed in tune, which is new.";
                case "safe": return "A safe. It is locked, and quite smug about it.";
                case "gnome": return "A gnome. He saw everything.";
                case "rocking_horse": return "A rocking horse, still going.";
                case "grandfather_clock": return "A grandfather clock. It is four minutes slow and has not noticed.";
                case "gramophone": return "A gramophone, with a record on it. Side two.";
                case "sewing_machine": return "A sewing machine, halfway along a hem.";
                case "trophy": return "A trophy. Second place, but polished.";
                case "birdcage": return "A birdcage. The door is open, so that went well.";
                case "jukebox": return "A jukebox. Somebody has paid for three more songs.";
                case "carousel_horse": return "A carousel horse, a long way from the others.";
                case "ships_wheel": return "A ship's wheel. Hard to port, by the look of it.";
                case "neon_sign": return "A neon sign, still buzzing.";
                case "chandelier": return "A chandelier. One hundred and twelve drops, one missing.";
                case "time_clock": return "The time clock. You are on time.";
                case "teapot": return "A teapot, warm. Nobody is asking.";
                case "diving_helmet": return "A diving helmet, dry since 1962.";
                case "telescope": return "A telescope, pointed at next door.";
                case "portrait": return "A portrait. He does not approve of this.";
                case "bell_brass": return "A brass bell. It has been waiting to say something.";
                case "weathervane": return "The weathervane. It points at you.";
                default: return "Found: " + Nice(DBF.Sim.Props.All[prop].Name) + ".";
            }
        }

        // ------------------------------------------------------------------ the last thing you build
        public int FinaleTotal => 16;
        bool Kept(string thing) { foreach (var id in S.KeptThings) foreach (var j in jobs) if (j.Id == id && j.KeepNote.IndexOf(thing, StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
        static FinalePiece P(string id, string name, string prop, float x, float y, float w, float h, string line, float z = 0) => new FinalePiece { Id = id, Name = name, Prop = prop, X = x, Y = y, W = w, H = h, Z = z, Line = line };
        static FinalePiece With(FinalePiece p, string prop, float x, float y, float z) { p.AlsoProp = prop; p.AlsoX = x; p.AlsoY = y; p.AlsoZ = z; return p; }

        /// X, Y = the middle of the piece in metres, ground at 0. The house stands on x = 0..7; the tree and the bench are its garden.
        public FinalePiece FinaleNext => S.FinalePieces >= FinaleTotal ? null : FinaleAt(S.FinalePieces);
        public FinalePiece FinaleAt(int i)
        {
            bool found(string k) => S.Keepsakes.Contains(k);
            // base 0 to .5 | floor .5 to .8, let into the walls | lower walls .5 to 3.2 | upper walls 3.2 to 5.6 | roof 5.6 to 8.2
            // The two back walls stand on the floor (.8 to 3.5, 3.5 to 5.9); the last .3 of the upper one is inside the roof.
            switch (i)
            {
                case 0: return P("foundation", "The foundation", "house_base", 3.5f, 0.25f, 7.0f, 0.5f, "Bricks from under Mr Bickerstaff's shed. They held up nothing much for forty years and are ready for something.");
                case 1: return P("floor", "The floor", "house_floor", 3.5f, 0.65f, 6.6f, 0.3f, "Sprung boards from the Grand. Dorothy led.");
                case 2: return P("piano", "The piano", "piano", 5.3f, 1.45f, 1.5f, 1.3f, found("piano") ? "It goes in before the walls, again. Middle C still sticks." : "Somebody has to learn on something.", 0.9f);
                case 3: return With(P("walls", "The left wall, and the one behind", "house_wall_l", 0.3f, 1.85f, 0.6f, 2.7f, "Tanner's Row brick, cleaned, one for each front door. The fire was lit before the wall was up."), "house_back", 3.5f, 2.15f, 1.54f);
                case 4: return P("wall_r", "The right wall", "house_wall_r", 6.7f, 1.85f, 0.6f, 2.7f, "Dad has checked it with his thumb. He says it will do. He has gone to stand behind the van for a minute.");
                case 5: return P("door", "The door", "house_door", 3.5f, 1.85f, 1.0f, 2.1f, "It opens inwards. You always have your hands full.", -1.35f);
                case 6: return P("window", Kept("cat") ? "The cat's window" : "The window", "house_window", 1.7f, 1.5f, 1.2f, 1.4f, Kept("cat") ? "The cat was in it the whole way up. It did not look down." : "A plain window, low enough for a cat. One has turned up. They do.", -1.3f);
                case 7: return With(P("upper_l", "Upstairs, on the left", "house_upper_l", 0.3f, 4.4f, 0.6f, 2.4f, "Boards off the chapel, painted. There is a window at the back for looking at the hill."), "house_back_upper", 3.5f, 4.7f, 1.54f);
                case 8: return P("upper_r", "Upstairs, on the right", "house_upper_r", 6.7f, 4.4f, 0.6f, 2.4f, "Number 5 and number 6 each sent a plank. They match. Nobody has told them.");
                case 9: return P("roof", "The roof", "house_roof", 3.5f, 6.9f, 7.6f, 2.6f, "Slates off the Row, and not too steep. It rains on it at once, out of habit.");
                case 10: return P("chimney", "The chimney", "house_chimney", 5.5f, 8.6f, 0.9f, 1.8f, "One brick has a name on it. The Hallams said it should be up high again.", 0.1f);
                case 11: return P("vane", "The weathervane", "weathervane", 1.7f, 8.85f, 0.8f, 1.3f, Kept("weathervane") || found("weathervane") ? "Dad put it up in 1983 and promised it to you. It has never once been right about the wind." : "Kev made it. It is meant to be a cockerel. It is a goose.", 0.1f);
                case 12: return P("lamp", "The lamp", "house_lamp", 1.7f, 2.5f, 0.35f, 0.6f, "Over the front window, lit, so that anybody can find the right house.", -1.5f);
                case 13: return P("gate", "The gate", "house_gate", -3.4f, 0.5f, 1.2f, 1.0f, "It squeaks. Mr Pell has offered to see to it. He has been offering for an hour and Maureen has let him.", -1.2f);
                case 14: return P("tree", "The tree", "tree", 9.4f, 2.3f, 3.2f, 4.6f, Kept("tree") ? "You went round it when you could have gone through it. Both already grown." : "A young one, no taller than Kev. It has all the time in the world.");
                case 15: return P("bench", "The bench", "bench", -1.6f, 0.425f, 1.6f, 0.85f, Kept("bench") ? "There is room for two and a goose. Sit down. It is up, and it is only Thursday." : "A new bench. It wants forty years and a lot of tea. Sit down. It is only Thursday.", -1.2f);
                default: return null;
            }
        }
        public void FinalePlaced()
        {
            if (S.FinalePieces < FinaleTotal) S.FinalePieces++;
            if (S.FinalePieces >= FinaleTotal && !S.Finished) { S.Finished = true; S.Job = 0; S.Today = Day.Monday; S.JobDown = 0; S.JobShifts = 0; S.SiteSave = ""; S.MondayTwist = ""; overtimeFor = -1; }
        }
    }
}
