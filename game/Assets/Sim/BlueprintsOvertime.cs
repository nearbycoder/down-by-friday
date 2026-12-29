namespace DBF.Sim
{
    public static partial class Blueprints
    {
        /// Work without end: a new building every time, a little bigger than the last.
        public static Blueprint Overtime(int level, int seed) => DrawOvertime(level, seed).P;
        internal static Bld DrawOvertime(int level, int seed) => Draw(Ids[level % Ids.Length], seed);
    }
}
