// The mid-week state in a few kilobytes. Garbage in means a fresh building, never an exception.
using System;
using System.IO;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        const uint Magic = 0x31464244;          // "DBF1"
        const byte SaveVersion = 2;             // 1: before walls could be dented. Still read.

        /// Overnight: the skips take the settled rubble. Returns tonnes per material.
        public float[] ClearRubble()
        {
            InitCrane(); jam = heave = 0; heaves = 0;                        // the crane is parked every night, with the ball hanging free
            var t = new float[(int)Mat.Count]; if (glued > 0) DropGlued();
            for (int i = 0; i < blockCount; i++)
            {
                int b = blocks[i].Body; if (b < 0 || b == Stand) continue; if (blocks[i].Prop >= 0) continue;
                // what lies about loose goes as well, unless it still rests on the building
                if (b != Pile && (b < FirstBody || !bodies[b].Alive || (rests[b] & 2) != 0 && bodies[b].Asleep)) continue;
                t[(int)blocks[i].Mat] += blocks[i].Mass; CountDown(i); CutBonds(i);
                blocks[i].Flags |= BlockFlags.Gone; blocks[i].Body = -1; if (b != Pile) MarkDirty(b);
            }
            SplitDirty(); RebuildStatic(); RebuildPile();
            for (int b = FirstBody; b < bodyCount; b++) if (bodies[b].Alive) Wake(b);
            sticks.Clear(); dynUsed = 0; contactCount = 0;
            return t;
        }

        static uint Sum(byte[] d, int from) { uint h = 2166136261; for (int i = from; i < d.Length; i++) h = (h ^ d[i]) * 16777619; return h; }

        public byte[] Save()
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(Magic); w.Write(0u); w.Write(SaveVersion);
                w.Write((ushort)n0); w.Write((ushort)Math.Min(bondCount, 65535)); w.Write(Shape());
                w.Write((byte)((keepIntact ? 1 : 0) | (mattressUsed ? 2 : 0) | (isDown ? 4 : 0))); w.Write(rng); w.Write((byte)Math.Min(255, dynUsed));
                for (int i = 0; i < n0; i++)
                {
                    ref Block b = ref blocks[i]; int s = b.Body == Stand ? 0 : (b.Flags & BlockFlags.Gone) != 0 || b.Body < 0 ? 1 : 2;
                    bool found = IsKeepsake(i) && (b.Flags & BlockFlags.Wet) != 0;
                    w.Write((byte)(s | (downF[i] ? 4 : 0) | (found ? 8 : 0) | (b.Damage > .01f ? 16 : 0) | (b.Body == Pile ? 32 : 0) | (s == 0 && Dented(i) ? 64 : 0)));
                    if (b.Damage > .01f) w.Write((byte)(Clamp(b.Damage, 0, 1) * 255)); if (s == 2) WritePose(w, i); else if (s == 0 && Dented(i)) { w.Write(b.Hx); w.Write(b.Hy); w.Write(b.Lx); w.Write(b.Ly); w.Write(b.Mass); }
                }
                for (int e = 0; e < bondCount; e++) w.Write((byte)(bonds[e].Alive && blocks[bonds[e].A].Body == Stand ? 1 + (int)(Clamp(bonds[e].Hp, 0, 1) * 254) : 0));
                int n = 0; for (int i = n0; i < blockCount; i++) if (blocks[i].Body >= 0) n++;
                w.Write((ushort)n);
                for (int i = n0; i < blockCount; i++)
                {
                    ref Block b = ref blocks[i]; if (b.Body < 0) continue;
                    w.Write((byte)b.Mat); w.Write((ushort)(b.Flags & ~(BlockFlags.Glued | BlockFlags.Hot))); w.Write(b.Skin); w.Write(b.Hx); w.Write(b.Hy); w.Write(b.Depth); w.Write(b.RestX); w.Write(b.RestY); w.Write(b.Mass); w.Write(b.Seed); w.Write((byte)(Clamp(b.Damage, 0, 1) * 255)); w.Write((short)b.Room); w.Write((byte)(b.Body == Pile ? 1 : 0)); WritePose(w, i);
                }
                w.Write((byte)Math.Min(255, rooms.Length)); for (int r = 0; r < Math.Min(255, rooms.Length); r++) w.Write((byte)(Clamp(rooms[r].Health, 0, 1) * 254 + (rooms[r].Lit ? 1 : 0)));
                w.Write((byte)Math.Min(255, pipes.Length)); for (int p = 0; p < Math.Min(255, pipes.Length); p++) w.Write(pipes[p].Burst);
                w.Flush(); var d = ms.ToArray(); uint c = Sum(d, 8); d[4] = (byte)c; d[5] = (byte)(c >> 8); d[6] = (byte)(c >> 16); d[7] = (byte)(c >> 24); return d;
            }
        }
        bool Dented(int i) { return blocks[i].Hx != dentX(i) || blocks[i].Hy != dentY(i); }
        float dentX(int i) { float h = bp.Blocks[i].Hx; return h > .01f ? h : .05f; }
        float dentY(int i) { float h = bp.Blocks[i].Hy; return h > .01f ? h : .05f; }
        void WritePose(BinaryWriter w, int i) { WorldPose(i, out float x, out float y, out float a); w.Write(x); w.Write(y); w.Write(a); }
        /// A fingerprint of the drawing, so a save never lands on a different building.
        uint Shape() { uint h = 2166136261; for (int i = 0; i < n0; i++) { h = (h ^ (uint)BitConverter.SingleToInt32Bits(bp.Blocks[i].Lx)) * 16777619; h = (h ^ (uint)BitConverter.SingleToInt32Bits(bp.Blocks[i].Ly)) * 16777619; h = (h ^ (uint)bp.Blocks[i].Mat) * 16777619; } return h; }

        public void Load(byte[] data)
        {
            Reset();
            if (data == null || data.Length < 24) return;
            try { if (!Read(data)) Reset(); } catch (Exception) { Reset(); }
        }

        bool Read(byte[] d)
        {
            if (BitConverter.ToUInt32(d, 0) != Magic || BitConverter.ToUInt32(d, 4) != Sum(d, 8)) return false;
            using (var r = new BinaryReader(new MemoryStream(d, false)))
            {
                r.ReadUInt32(); r.ReadUInt32(); int ver = r.ReadByte(); if (ver < 1 || ver > SaveVersion) return false;
                if (r.ReadUInt16() != n0 || r.ReadUInt16() != Math.Min(bondCount, 65535) || r.ReadUInt32() != Shape()) return false;
                int f = r.ReadByte(); keepIntact = (f & 1) != 0; mattressUsed = (f & 2) != 0; isDown = (f & 4) != 0; rng = r.ReadUInt32(); if (rng == 0) rng = 1; dynUsed = r.ReadByte();
                downMass = 0; downTick = 0;
                for (int i = 0; i < n0; i++)
                {
                    int s = r.ReadByte(); float dmg = (s & 16) != 0 ? r.ReadByte() / 255f : 0; int st = s & 3; blocks[i].Damage = dmg;
                    if ((s & 4) != 0) CountDown(i); if ((s & 8) != 0) blocks[i].Flags |= BlockFlags.Wet;
                    if (st == 0)
                    {
                        if ((s & 64) == 0) continue; ref Block q = ref blocks[i]; float hx = r.ReadSingle(), hy = r.ReadSingle(), x = r.ReadSingle(), y = r.ReadSingle(), m0 = r.ReadSingle();
                        if (!(hx > .005f && hx <= q.Hx + .01f && hy > .005f && hy <= q.Hy + .01f && Abs(x - q.Lx) < 1 && Abs(y - q.Ly) < 1 && m0 > 0 && m0 <= q.Mass * 1.01f)) return false;
                        if (Counts(i)) downMass += Math.Max(0, q.Mass - m0); q.RestX += x - q.Lx; q.RestY += y - q.Ly; q.Hx = hx; q.Hy = hy; q.Lx = x; q.Ly = y; q.Mass = m0; wx[i] = x; wy[i] = y; continue;
                    }
                    int b = blocks[i].Body; if (b >= FirstBody) FreeBody(b); CutBonds(i); blocks[i].Body = -1;
                    if (st == 1) { blocks[i].Flags |= BlockFlags.Gone; continue; }
                    if (!ReadPose(r, i)) return false; Settle(i, (s & 32) != 0);
                }
                for (int e = 0; e < bondCount; e++) { int v = r.ReadByte(); if (v == 0) KillBond(e); else if (bonds[e].Alive) bonds[e].Hp = (v - 1) / 254f; }
                int n = r.ReadUInt16();
                for (int k = 0; k < n; k++)
                {
                    int i = NewBlock(); if (i < 0) return false; InitSide(i); downF[i] = true; ref Block b = ref blocks[i]; b = default(Block); b.Prop = -1;
                    b.Mat = (Mat)Math.Min((int)r.ReadByte(), (int)Mat.Count - 1); b.Flags = (BlockFlags)r.ReadUInt16() & ~(BlockFlags.Gone | BlockFlags.Baked); b.Skin = r.ReadByte(); b.Hx = r.ReadSingle(); b.Hy = r.ReadSingle(); b.Depth = r.ReadSingle(); b.RestX = r.ReadSingle(); b.RestY = r.ReadSingle(); b.Mass = r.ReadSingle(); b.Seed = r.ReadUInt32(); b.Damage = r.ReadByte() / 255f; b.Room = r.ReadInt16(); bool pile = r.ReadByte() != 0;
                    if (!(b.Hx > .005f && b.Hx < 50 && b.Hy > .005f && b.Hy < 50 && b.Mass > 0 && b.Mass < 1e5f) || Bad(b.RestX) || Bad(b.RestY)) return false;
                    if (!ReadPose(r, i)) return false; Settle(i, pile);
                }
                int m = r.ReadByte(); for (int k = 0; k < m; k++) { int v = r.ReadByte(); if (k < rooms.Length) { rooms[k].Health = v < 2 ? 0 : (v & ~1) / 254f; rooms[k].Lit = (v & 1) != 0 && rooms[k].Health > 0; } }
                m = r.ReadByte(); for (int k = 0; k < m; k++) { bool v = r.ReadBoolean(); if (k < pipes.Length) pipes[k].Burst = v; }
            }
            // let the statics catch up at once, so nothing twitches when the day begins
            events.Clear(); looseCheck = true; DropUnanchored(); events.Clear(); RebuildStatic(); RebuildPile();
            SyncK(); factorAt = 0; Factor(long.MaxValue); factoring = false; structChanged = false; factorFrom = rows; SolveLoads(); loadsChanged = true; stressLive = true;
            for (int i = 0; i < bodyCount; i++) backStrain[i & 511] = 0;
            // what stood wounded last night stands in the morning: how far each joint was trusted is not in the save, so work it out again
            proofDue = true; fellAt = -9999; Proof();
            return true;
        }
        bool ReadPose(BinaryReader r, int i)
        {
            float x = r.ReadSingle(), y = r.ReadSingle(), a = r.ReadSingle(); if (Bad(x) || Bad(y) || Bad(a) || Abs(x) > 2000 || Abs(y) > 2000 || Abs(a) > 1e5f) return false;
            wx[i] = x; wy[i] = y; wc[i] = MathF.Cos(a); ws[i] = MathF.Sin(a); return true;
        }
        void Settle(int i, bool pile)
        {
            if (pile) { ref Block b = ref blocks[i]; b.Body = Pile; b.Lx = wx[i]; b.Ly = wy[i]; b.La = MathF.Atan2(ws[i], wc[i]); b.Flags |= BlockFlags.Baked; return; }
            tmpC[0] = i; int bi = NewBody(tmpC, 0, 1, 0, 0, 0, wx[i], wy[i]); if (blocks[i].Prop >= 0) { bodies[bi].Asleep = true; bodies[bi].Still = 10; rests[bi] = 1; }
        }
    }
}
