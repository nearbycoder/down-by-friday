// The middle of the week. A job of four or five days has something short and new to say on most of them.
using System;
using System.Collections.Generic;

namespace DBF.Rules
{
    public static partial class StoryBook
    {
        static Func<GameRules, bool> From(Day d) => r => r.S.Today >= d;
        const Day Tue = Day.Tuesday, Wed = Day.Wednesday, Thu = Day.Thursday, Fri = Day.Friday;

        /// Shown before anything general, so that the people on the job get their say while the job is on.
        static IEnumerable<StoryBeat> Weeks() => new[]
        {
            // 0
            B("w_green2", "start", "Mrs Okafor", "I have moved the dahlias back a yard. They did not enjoy yesterday. Second place at the least, I should think, if they can hold their nerve.", "flower_bed", 0, "greenhouse", From(Tue)),
            B("w_privy2", "start", "Miss Dunmore", "It has stood up to four generations of us and two lodgers. Do not feel badly about needing a second day.", "teapot", 0, "privy", From(Tue)),
            B("w_garage2", "start", "Mr Pargeter", "I note that my half has had more holes put in it than hers. I am not complaining. I am noting.", "letter", 0, "garage", From(Tue)),
            B("w_garage3", "yard", "Mrs Pargeter", "He has been out counting the holes. I have been out counting him.", "letter", 0, "garage", From(Wed)),
            // 1
            B("w_end2", "start", "Duty solicitor, for the estate", "I am asked to record that the cat watched the whole of yesterday from the window and ate well.", "cat_window", 1, "endhouse", From(Tue)),
            B("w_end3", "yard", Kev, "Next door knocked. They said is it always this loud. I said no, sometimes it works.", "hi_vis", 1, "endhouse", From(Wed)),
            B("w_shop2", "start", "Mrs Desai", "We have opened anyway. Mind the step, it is where the wall was. Kev has had two pasties and not mentioned it.", "gramophone", 1, "cornershop", From(Tue)),
            B("w_shop3", "yard", Maureen, "Somebody rang the phone box and I answered it. It was a wrong number, and a very nice one. We spoke for an hour.", "phone_box", 1, "cornershop", From(Wed)),
            B("w_two2", "start", "Number 5", "Please could you tell number 6 that their half of the ceiling is in our half of the kitchen.", "letter", 1, "twodown", From(Tue)),
            B("w_two3", "yard", "Number 6", "Please could you tell number 5 that they may keep it.", "letter", 1, "twodown", From(Wed)),
            B("w_chapel2", "start", "The organist", "I played it out last night, with the roof half off. It has never sounded so well. You could hear it in the next parish, where they asked me to stop.", "bell_brass", 1, "chapel", From(Tue)),
            B("w_chapel3", "yard", Kev, "Found eleven hymn books and a sausage roll in the organ. I've put them in order. Of date.", "hi_vis", 1, "chapel", From(Wed)),
            B("w_chapel4", "start", "Reverend Tull", "They tell me a building is only the people. I have looked at the people. I think it was mostly the beams.", "bell_brass", 1, "chapel", From(Thu)),
            B("w_row2", "start", "A girl at number 10", "My gran was born in the house that isn't there. She says it was the best one. She says that about everything that isn't there.", "letter", 1, "row", From(Tue)),
            B("w_row3", "start", Maureen, "They have put chairs out. Two rows, and a gap where the aisle would be. Somebody is taking money and it is not us.", "radio", 1, "row", From(Wed)),
            B("w_row4", "yard", Dad, "I pointed the end wall of that row in 1961. If it is giving you trouble, I am sorry, and also I am not.", "betting_slip", 1, "row", From(Thu)),
            B("w_row5", "start", Pell, "I have brought a second chair, for Miss Halloran. It was going spare. I bought it specially.", "clipboard", 1, "row", From(Fri)),
            // 2
            B("w_kiosk2", "start", "Luca", "Half a kiosk and I sold twice as much. I am doing a flavour. It is called Tuesday. It has bits in.", "ice_cream_cone", 2, "kiosk", From(Tue)),
            B("w_arcade2", "start", "Winnie Sparks", "Somebody won last night. The wall went, the machine tipped, and out it all came. First time since we opened. I let him keep it.", "arcade", 2, "arcade", From(Tue)),
            B("w_arcade3", "yard", Kev, "Put a penny in one lying on its side. It told my fortune. It says I'm going to travel. I've been to Saltby, so.", "arcade", 2, "arcade", From(Wed)),
            B("w_arcade4", "start", "The widow in Cromer", "I have four shillings on Thursday, dear. No pressure. It is only the gas.", "letter", 2, "arcade", From(Thu)),
            B("w_board2", "start", "Mrs Ruddock", "Room 7 has asked whether there will be hot water. There is no longer a Room 7. I have told him ten minutes.", "letter", 2, "boarding", From(Tue)),
            B("w_board3", "yard", Maureen, "Mrs Ruddock has charged Kev for a night. He leaned on the front desk after nine.", "mug", 2, "boarding", From(Wed)),
            B("w_board4", "start", "Room 7", "I have been here since 1966 and I never liked the view. It has come on a great deal this week.", "letter", 2, "boarding", From(Thu)),
            B("w_lido2", "start", "Saltby Bathing Club", "Eleven of us this morning. The deep end is now the only end. We consider this an improvement.", "diving_helmet", 2, "lido", From(Tue)),
            B("w_lido3", "yard", Pell, "I went in. Miss Halloran held my glasses. I should like it recorded that it was four degrees and that I am still a man of fifty six.", "clipboard", 2, "lido", From(Wed)),
            B("w_lido4", "start", Kev, "They've asked me to join. The rule is you can't say it's cold. That's the only rule. I lasted one word.", "hi_vis", 2, "lido", From(Thu)),
            B("w_grand2", "start", "The head porter, retired", "Mind the lift shaft. We lost a whole wedding cake down there in 1964, and I have always felt that it is not finished.", "chandelier", 2, "grand", From(Tue)),
            B("w_grand3", "start", "Mr Finch, on the bench", "That was my floor you did yesterday. I heard the bath go. It always did make a fuss.", "bench", 2, "grand", From(Wed)),
            B("w_grand4", "dusk", Kev, "Mr Finch showed me the waltz. In the car park. I've got it, except for the feet.", "hi_vis", 2, "grand", From(Thu)),
            B("w_grand5", "start", Maureen, "Friday, and the whole front is out with deckchairs. Mr Finch has put a flower in his coat. Do not look at him, or I shall go again.", "radio", 2, "grand", From(Fri)),
            // 3
            B("w_gate2", "start", "The bus driver", "Request stop. I have been stopping here for nobody for nine years. Today there was a goose. I let her on.", "bus_shelter", 3, "gatehouse", From(Tue)),
            B("w_gate3", "yard", "Acting Works Manager", "I have found the key to the gate. I realise that this is a bit late in the day for the gate.", "time_clock", 3, "gatehouse", From(Wed)),
            B("w_chim2", "start", "The Hallams", "Dad has been out since six, telling people which course was laid in the rain. He says you can tell. You cannot tell. Please do not say.", "brick_stack", 3, "chimney", From(Tue)),
            B("w_chim3", "yard", Kev, "There's a man selling tea towels with the chimney on. I asked what he'll do next week. He turned one over. It's just the sky.", "hi_vis", 3, "chimney", From(Wed)),
            B("w_bunk2", "start", "Signal Club", "Second ballot. Nine to four that it cannot be done. Three of us have changed sides, one of them twice.", "safe", 3, "bunker", From(Tue)),
            B("w_bunk3", "start", "A coal merchant", "If any of that is going begging I have a lorry, two sons, and no questions.", "letter", 3, "bunker", From(Wed)),
            B("w_bunk4", "yard", Maureen, "I have washed everything twice. The sheets are still grey. I have decided that they are grey sheets.", "mug", 3, "bunker", From(Thu)),
            B("w_bunk5", "start", "Signal Club", "The members have stopped voting, and are just watching with their mouths open. The minutes will say \"discussion\".", "safe", 3, "bunker", From(Fri)),
            B("w_turb2", "start", "R. Askew, night shift", "Number 3 set was called Doris. The other two did not have names. We did not want to be unprofessional.", "turbine", 3, "turbine", From(Tue)),
            B("w_turb3", "dusk", Kev, "I turned Doris over by hand. She went round for eleven minutes. Nobody said anything. Then somebody put the kettle on.", "turbine", 3, "turbine", From(Wed)),
            B("w_turb4", "yard", Dad, "I had an offer from this place in 1970. Night shift, good money. I told them I had a daughter to put to bed.", "betting_slip", 3, "turbine", From(Thu)),
            B("w_turb5", "start", "R. Askew, night shift", "We have come in for the last one. All nineteen of us, in our good coats. We will stand at the back. We always did.", "portrait", 3, "turbine", From(Fri)),
            B("w_cool2", "start", "The headmistress", "I set an essay called \"What I can see from my window\". I have had thirty one copies of the same essay. This week, for once, they vary.", "crayon_note", 3, "cooling", From(Tue)),
            B("w_cool3", "start", "The peregrine man", "They have moved to the church. I moved them a brick at a time, over a year, so that they would not notice. They noticed.", "telescope", 3, "cooling", From(Wed)),
            B("w_cool4", "start", Kev, "I shouted hello into it. It said hello back, but lower, and about a second later. I think we're mates.", "hi_vis", 3, "cooling", From(Thu)),
            B("w_cool5", "start", "Cold Ash", "The bakery has sold out of everything shaped like a cooling tower. That was, we admit, only the buns.", "letter", 3, "cooling", From(Fri)),
            // 4
            B("w_park2", "start", "Citywide Parking", "Level 2 is now part of Level 1. We have adjusted the tariff to reflect this. It has gone up.", "letter", 4, "carpark", From(Tue)),
            B("w_park3", "yard", Kev, "I moved the Volvo to the tree's side so it's safe. It's got another ticket. I've been stood next to it the whole time.", "hi_vis", 4, "carpark", From(Wed)),
            B("w_park4", "start", "A woman with a photograph", "This is the orchard, and that is my mother up the ladder. That one there is your tree. I thought it should know somebody remembers it short.", "tree", 4, "carpark", From(Thu)),
            B("w_bank2", "start", "Threadgold and Sons", "A customer walked in through the side wall this morning, as it was quicker, and queued. We were very moved.", "safe", 4, "bank", From(Tue)),
            B("w_bank3", "yard", Maureen, "They have sent a form for the biscuits. I have sent one back for the form.", "mug", 4, "bank", From(Wed)),
            B("w_bank4", "start", "Mr Threadgold, the youngest", "I wanted to be a gardener. I looked up yesterday and there was light on my desk. I have ordered some seeds.", "plant", 4, "bank", From(Thu)),
            B("w_office2", "start", "Facilities", "There is a fire drill at eleven. Please ignore it. We could not find out how to turn it off, and now we are frightened to.", "letter", 4, "office", From(Tue)),
            B("w_office3", "yard", Kev, "Nine floors and every clock says a different time. I think everybody was just going by when they felt like leaving.", "hi_vis", 4, "office", From(Wed)),
            B("w_office4", "start", "The plant, fourth floor", "(There is a note tied to the pot. \"Water me Tuesdays. Talk to me Thursdays. J. from Accounts, 1988.\")", "plant", 4, "office", From(Thu)),
            B("w_office5", "start", "J. from Accounts", "I saw it on the news. I shouted at the television that is my window. My husband asked what I could ever see from it. Him, as it happens. He parked cars.", "letter", 4, "office", From(Fri)),
            B("w_sign2", "start", "The night porter", "A couple came to the desk at two in the morning and asked for the honeymoon suite. I showed them where it had been. They were delighted, and stayed an hour.", "neon_sign", 4, "signhotel", From(Tue)),
            B("w_sign3", "yard", Maureen, "Found the T. It was in a nightclub across the road, being a table. They are very sorry and would like to keep it.", "neon_sign", 4, "signhotel", From(Wed)),
            B("w_sign4", "start", "Room 212", "I only ever stayed the one night. I left a letter behind the radiator, for whoever had the room next. If it was you, I hope that it helped.", "letter", 4, "signhotel", From(Thu)),
            B("w_sign5", "start", "The night porter", "I have given the day staff the week off. I have never seen it in daylight, you know. It needed a wash.", "neon_sign", 4, "signhotel", From(Fri)),
            B("w_mer2", "start", "The window cleaner", "I had just got to the top. Nineteen years I have been getting to the top. Then I start again. You carry on, love, I am having a sit down.", "letter", 4, "meridian", From(Tue)),
            B("w_mer3", "start", "Mr Bickerstaff", "Saw you on the news. I said to the wife that is the girl who did my shed. She said which shed. I said the shed, woman. I have taken the bench out to the gap to think about it.", "gnome", 4, "meridian", From(Wed)),
            B("w_mer4", "yard", Kev, "You can see everything from up here. I found Tanner's Row. I found the sea. I can't find where we started, but it's only small.", "hi_vis", 4, "meridian", From(Thu)),
            // 5
            B("w_yard2", "start", Kev, "I did the hut roof when I was new. You can tell which bit. It's the bit that's still up.", "hi_vis", 5, "yard", From(Tue)),
            B("w_yard3", "start", Pell, "I have inspected this yard eleven times and never once found a fault. There were faults. I liked the tea.", "clipboard", 5, "yard", From(Wed)),
            B("w_yard4", "start", Dad, "No slip today. I have nothing to add. I only wanted to see how you did the corner.", "betting_slip", 5, "yard", From(Thu)),
        };

        /// Any town, any quiet evening. One at a time, when nobody on the job has anything to say.
        static IEnumerable<StoryBeat> Quiet() => new[]
        {
            B("q0_weather", "dusk", Maureen, "Rain by Thursday, the paper says. It said that last week as well. One of these weeks it will be right, and they will be unbearable.", "radio", 0, when: r => r.S.Shifts >= 3),
            B("q0_leek", "dusk", "Mr Bickerstaff", "I have been asked to deny feeding the leek. I deny it.", "letter", 0, when: r => r.S.Shifts >= 5),
            B("q0_kevtea", "yard", Kev, "Your aunt asked how I take my tea. I said as it comes. It came with a list of jobs.", "mug", 0, when: r => r.S.Shifts >= 4),
            B("q1_milk", "dusk", "The milkman", "I have left eleven pints on a doorstep. It is only the doorstep now. I did not know what else to do.", "letter", 1, when: r => r.S.Shifts >= 9),
            B("q1_kids", "yard", "Four children, on the wall", "When you are finished can we have the big hole.", "crayon_note", 1),
            B("q1_kev", "dusk", Kev, "A lady gave me a photo of her wedding outside number 12. I said don't you want it. She said she's got the husband.", "hi_vis", 1, when: r => r.S.Shifts >= 14),
            B("q1_dad", "yard", Dad, "7.10 Chepstow, Second Helping, each way.\n\nOther side: a long line with a short line leaning on it. \"Stairs. Not too steep. I am not getting younger.\"", "betting_slip", 1, when: r => r.S.JobsDone >= 7),
            B("q1_mau", "dusk", Maureen, "I found your first drawing in the desk. It is of a house. There is a big round thing next to it. We thought that it was the sun.", "job_sheet", 1, when: r => r.S.JobsDone >= 7),
            B("q2_gull", "dusk", Maureen, "A gull has had the sandwiches, the bag and part of the receipt. I have put it down as catering.", "radio", 2),
            B("q2_goose", "yard", Kev, "Barbara met the gulls. There's fewer gulls now. I don't mean anything by it. They've moved.", "goose", 2, when: r => r.S.JobsDone >= 10),
            B("q2_postcard", "dusk", "Mrs Okafor, a postcard", "Recount granted. It was the leek after all. It turns out that you can get attached to coming second.", "letter", 2, when: r => r.S.JobsDone >= 10),
            B("q2_kevrock", "yard", Kev, "Bought your aunt a stick of rock. It says Saltby all the way through. She said that's what she likes in a person.", "hi_vis", 2, when: r => r.S.JobsDone >= 12),
            B("q2_dadsea", "dusk", Maureen, "He proposed to your mum on that front, in the rain. She said yes, and could they do the rest of it indoors.", "radio", 2, when: r => r.S.JobsDone >= 13),
            B("q3_dark", "dusk", Kev, "It gets dark here all at once. Like somebody's done it. I waved at the switch.", "hi_vis", 3),
            B("q3_pargeter", "yard", "J. and M. Pargeter, a card", "We have bought one lawnmower. It took all of Saturday to agree on it. Best Saturday in years.", "letter", 3, when: r => r.S.JobsDone >= 15),
            B("q3_flask", "dusk", Pell, "I have returned Miss Halloran's flask. I washed it. I then found I had no reason to go back, so I borrowed it again.", "clipboard", 3, when: r => r.S.JobsDone >= 15),
            B("q3_canary", "yard", "The canteen", "You are all on the list for dinners. It is a very old list. You are the only ones on it who are answering.", "letter", 3, when: r => r.S.JobsDone >= 16),
            B("q3_dadcold", "dusk", Dad, "6.15 Catterick, Warm Slippers, a pound.\n\nOther side: a square inside a square. \"Fire goes here. Then everybody sits here.\"", "betting_slip", 3, when: r => r.S.JobsDone >= 17),
            B("q4_lights", "dusk", Kev, "When a building's gone the lights behind it come through. I counted forty new ones tonight. New to us, I mean.", "hi_vis", 4),
            B("q4_lunch", "yard", Maureen, "Nine pounds for a sandwich. I asked the man what was in it. He said rocket. I said I should think so.", "radio", 4, when: r => r.S.JobsDone >= 19),
            B("q4_finch", "dusk", "Mr Finch, a postcard", "I have taken a small room with a big window. The lady downstairs dances. She leads. I have told nobody, except you.", "letter", 4, when: r => r.S.JobsDone >= 21),
            B("q4_kevoffer", "yard", Kev, "A firm here offered me a job. Bigger crane. I asked who does the radio, and they said it's an app.", "hi_vis", 4, when: r => r.S.JobsDone >= 22),
            B("q4_askew", "dusk", "R. Askew, a card", "Still not used to the quiet. My daughter has given me a small fan. I have called it Doris.", "letter", 4, when: r => r.S.JobsDone >= 22),
            B("q4_pellwalk", "yard", Maureen, "Mr Pell walked me to the van. It is parked eleven feet from the office. It took forty minutes.", "radio", 4, when: r => r.S.JobsDone >= 23),
            B("q5_tea", "dusk", Maureen, "I have been round with a pencil, writing on things. Keep, keep, keep. I have run out of things and I am still holding the pencil.", "mug", 5, when: r => !r.FinaleReady),
            B("late_7", "late", "The client", "I have told everybody it is deliberate. Please look deliberate.", "letter"),
            B("late_8", "late", Dad, "I once had one go to the following Friday. It was a Friday. Nobody asked which.", "betting_slip"),
            B("late_9", "late", Maureen, "Mr Pell has a stamp that says OVERDUE. He has never used it. He showed it to me, that is all. He is very pleased with it.", "clipboard"),
            B("late_10", "late", "Barbara", "(The goose has sat down facing the building. She can wait. She would like that understood.)", "goose"),
        };
    }
}
