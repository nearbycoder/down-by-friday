// What the screens, the sound and the picture may ask of the game, and what it tells them. Implemented by Game (Game/Game.cs).
using System;
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;

namespace DBF.Game
{
    public enum Phase { Title, Shift, Dusk, Yard, Move, Finale, Credits }

    public interface IGame
    {
        Phase Phase { get; }
        IRules Rules { get; }
        ISite Site { get; }                 // the building on screen (also behind the title)
        Settings Settings { get; }
        float ShiftTime { get; }            // 0..1 through the working day
        float Hour { get; }                 // clock hour of the light, 6..21
        bool Paused { get; set; }
        bool TouchDevice { get; } bool PadActive { get; }
        Tally LastTally { get; }
        StoryCard Card { get; }             // story card on screen, or null
        bool ActionHeld { get; set; }       // the on-screen "let go" button writes here
        Station? AtStation { get; }         // yard: which bench the camera is at, null = the whole yard

        void Start_();                      // title -> first shift, or wherever the save says
        void EndShift();                    // knock off early
        void NextShift();                   // yard -> next day
        void GoTo(Station? s);
        bool Buy(string id); void Toggle(string id); void Refund(string id);
        void Move(Station melt);
        void TakeAway(bool a);
        void DismissCard();
        void Thump(); void LightFuse(); void ArmDynamite(bool on); bool DynamiteArmed { get; }
        string ExportSave(); bool ImportSave(string text); void ResetSave();
        void ApplySettings();               // after the settings page changed something; also saves them

        event Action<Phase> PhaseChanged;
        event Action<double, Vector2, float> Earned;     // money, world position, size 0..1: merged popup
        event Action<StoryCard> CardShown;
        event Action<string> Toast;                       // short notices ("The bench is still there.")
        event Action<UpgradeDef> Bought;
        event Action<SimEvent> SimEvent;                  // every simulation event, for sound and dust
        event Action<float> FallEnded;                    // tonnes that came down in one go
    }

    [Serializable]
    public sealed class Settings
    {
        public float Master = .9f, Music = .7f, Effects = .9f, Ambience = .7f;
        public int Quality = -1;              // -1 automatic, 0 low .. 3 ultra
        public float TextSize = 1f;           // .85 .. 1.5
        public bool ReducedMotion, LowFlashes, ColourCues, LeftHanded, HoldToSwing;
        public float Shake = 1f;
        public bool Captions = true, Fps;
        public bool[] Lab = { true, true, true, true, true, true, true, true, true, true, true, true };   // the twelve techniques, in the order of docs/GRAPHICS.md
    }

    public static class Lab
    {
        public static readonly string[] Names = { "Procedural noise", "Normal mapping", "Roughness map", "Ambient occlusion", "Soft directional shadows", "Subsurface scattering", "Planar reflection", "Water caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES filmic tone mapping" };
        /// Shader global: bit i set = technique i on. _LabA = (noise, normal, roughness, ao), _LabB = (shadow, sss, reflection, caustics), _LabC = (fresnel, fog, bloom, aces); 1 or 0 each.
        public static readonly int A = Shader.PropertyToID("_LabA"), B = Shader.PropertyToID("_LabB"), C = Shader.PropertyToID("_LabC");
        public static void Push(bool[] l) { float f(int i) => l == null || i >= l.Length || l[i] ? 1 : 0; Shader.SetGlobalVector(A, new Vector4(f(0), f(1), f(2), f(3))); Shader.SetGlobalVector(B, new Vector4(f(4), f(5), f(6), f(7))); Shader.SetGlobalVector(C, new Vector4(f(8), f(9), f(10), f(11))); }
    }
}
