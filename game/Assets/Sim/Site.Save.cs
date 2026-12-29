using System;
namespace DBF.Sim
{
    public sealed partial class Site
    {
        public byte[] Save() { return Array.Empty<byte>(); }
        public void Load(byte[] data) { }
        public float[] ClearRubble()
        {
            var t = new float[(int)Mat.Count];
            for (int i = 0; i < blockCount; i++) if (blocks[i].Body == Pile) { t[(int)blocks[i].Mat] += blocks[i].Mass; blocks[i].Flags |= BlockFlags.Gone; blocks[i].Body = -1; }
            RebuildStatic(); RebuildPile(); for (int b = FirstBody; b < bodyCount; b++) if (bodies[b].Alive) Wake(b);
            return t;
        }
    }
}
