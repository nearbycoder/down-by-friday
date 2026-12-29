// The contract between the rules (plain C#) and the game. Rules owns money, upgrades, jobs, the calendar, the story and the save.
using System;
using System.Collections.Generic;
using DBF.Sim;

namespace DBF.Rules
{
    public enum Station : byte { Ball, Chain, Engine, Boom, Crew, Sorting, Count }   // six places in the yard
    public enum Day : byte { Monday, Tuesday, Wednesday, Thursday, Friday, Overtime }

    public sealed class UpgradeDef
    {
        public string Id = "", Name = "", Line = "";   // Line: one dry sentence, says what changes in your hands
        public Station Station;
        public int Town;                 // first town (0..4) that sells it
        public double Cost;
        public string Needs = "";        // upgrade id, or empty
        public string Excludes = "";     // the other half of an either/or. Swapping is free
        public bool ChangesVerb;         // one of the twelve or more that change how you play
        public string Icon = "";         // models/out/<icon>.glb shown on the bench
    }

    public sealed class JobDef
    {
        public string Id = "", Name = "", Address = "", Client = "", Brief = "";   // Brief: two short lines on the job sheet
        public int Town, Index;          // Index within the town
        public string Blueprint = "";    // Blueprints.Build(id)
        public string Keepsake = "";     // Props name hidden inside
        public string KeepNote = "";     // what to keep standing
        public string DoneNote = "", LateNote = "";   // the letter afterwards, on time or late
        public double Pay;               // on-time bonus
        public double Rate;              // money per tonne of brick on this job
        public float Hour0 = 8f, Hour1 = 17.5f;       // the light at the start and end of a shift
        public byte Weather;             // 0 clear 1 haze 2 after rain 3 rain 4 sea mist 5 frost 6 storm light
    }

    public sealed class TownDef { public string Name = "", Line = "", Postmark = ""; public int Act; public string[] Jobs = Array.Empty<string>(); }

    /// What melting down one part of the old crane gives you for good.
    public sealed class MeltDef { public Station Part; public string Name = "", Line = ""; }

    [Serializable]
    public sealed class GameState
    {
        public int Version = 1;
        public double Money, MoneyThisTown, MoneyEver;
        public double TonnesEver;
        public List<string> Owned = new List<string>();
        public List<string> Off = new List<string>();        // owned but switched off (the other branch is in use)
        public List<string> Keepsakes = new List<string>();
        public List<string> KeptThings = new List<string>();  // job ids whose marked thing survived
        public List<Station> Melted = new List<Station>();
        public int Town; public int Job; public Day Today = Day.Monday;
        public int DaysWorked, JobsDone, JobsOnTime, Shifts;
        public float JobDown;                                  // progress kept between days
        public int JobShifts;                                  // days already spent on this building
        public string SiteSave = "";                           // base64 of ISite.Save(), mid-week
        public int Seed = 1;
        public List<string> StorySeen = new List<string>();
        public string MondayTwist = "";                        // what missing Friday changed
        public long LastSeenUtc;                               // unix seconds, only ever used forwards and capped
        public double AwayMoney; public string AwayNote = "";
        public int FinalePieces;                               // pieces placed in the last building
        public bool Finished; public int OvertimeLevel;
        public double PlaySeconds;
        public float BiggestFall;                              // tonnes in one go
    }

    /// One shift's pay, itemised so the dusk card can count it up.
    public sealed class Tally
    {
        public double Rubble, Combo, OnTime, Keep, Keepsake, Sorting, Total; public double Day;   // Day: what today's condition added
        public float Tonnes, BiggestFall; public bool JobDone, OnTimeDone, KeptIt; public string KeepsakeFound = "";
        public List<(string label, double amount)> Lines = new List<(string, double)>();
    }

    /// The whole rulebook. Implemented by GameRules (Rules/GameRules.cs).
    public interface IRules
    {
        /// The line about this morning, and what it does. Empty on an ordinary day.
        string DayNote { get; } string DayHelp { get; }
        GameState S { get; }
        IReadOnlyList<UpgradeDef> Upgrades { get; }
        IReadOnlyList<JobDef> Jobs { get; }
        IReadOnlyList<TownDef> Towns { get; }
        IReadOnlyList<MeltDef> Melts { get; }
        JobDef CurrentJob { get; }
        CraneSpec Crane();                             // from owned upgrades and melted parts
        float ShiftSeconds { get; }                    // 60..90, longer with floodlights
        bool Has(string upgradeId); bool Active(string upgradeId);
        bool CanSee(UpgradeDef u); bool CanBuy(UpgradeDef u);
        bool Buy(string id); void Toggle(string id);   // Toggle swaps either/or halves, free
        void Refund(string id);                        // full price back
        // the working day
        void BeginShift();
        /// Feed every sim event; returns money earned right now (for the popup), already added to the state.
        double OnEvent(in SimEvent e, ISite site);
        double ComboNow { get; }                       // multiplier for the fall in progress, 1 = none
        Tally EndShift(ISite site);                    // also moves the calendar on; job complete if site.IsDown
        // between towns
        bool CanMove { get; } void Move(Station melt);
        // time away: full credit up to a cap, returned as a postcard with two choices
        (string text, string choiceA, string choiceB) Away(long nowUtc); double TakeAway(bool a);
        // story: what to show now ("" = nothing). Marked as seen when returned.
        StoryCard NextStory(string moment);            // moments: title, start, dusk, yard, late, move, finale, credits
        // the finale
        int FinaleTotal { get; } FinalePiece FinaleNext { get; } void FinalePlaced();
        string Serialize(); bool Deserialize(string text);   // versioned text, survives damage by returning false
    }
    public sealed class StoryCard { public string Id = "", From = "", Text = "", Prop = ""; }
    public sealed class FinalePiece { public string Id = "", Name = "", Line = "", Prop = ""; public float X, Y, W, H;
        public float Z;                                // depth of the middle, metres, Unity way round: negative is nearer the player
        public string AlsoProp = ""; public float AlsoX, AlsoY, AlsoZ;   // comes up on the same hook: the back wall with the left one. Empty = nothing
    }
}
