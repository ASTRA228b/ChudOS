// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class PracticeGames : ExpansionWindowFeature
{
    private Vector3 origin, velocity, priorHand;
    private readonly List<Transform> pieces = new();
    private readonly List<Vector3> velocities = new();
    private readonly List<AudioClip> notes = new();
    private AudioSource? audio;
    private int score, activeNote = -1, domino;
    private float next, started;
    private string status = "Local practice game. Use Reset to move the play area.";
    protected override void Setup()
    {
        OpenWindow(873900 + Array.IndexOf(Modes, Mode), Mode);
        origin = CreativeTools.Position + CreativeTools.Head.forward * 0.7f; origin.y = CreativeTools.Head.position.y - 0.4f;
        priorHand = CreativeTools.Right.position; started = Time.unscaledTime;
        int count = Mode == "Gravity Billiards" ? 8 : Mode == "Domino Puzzle Challenges" ? 10 : Mode == "Laser Harp" ? 8 : Mode == "Hand Maze" ? 64 : 1;
        for (int i = 0; i < count; i++)
        {
            Vector3 point = origin + new Vector3(i % 8 * 0.06f, 0, i / 8 * 0.06f);
            var obj = Shape("Practice Piece", Mode == "Domino Puzzle Challenges" || Mode == "Hand Maze" ? PrimitiveType.Cube : PrimitiveType.Sphere, point, Mode == "Domino Puzzle Challenges" ? new Vector3(0.035f, 0.16f, 0.06f) : Vector3.one * 0.035f);
            pieces.Add(obj.transform); velocities.Add(Vector3.zero);
            if (Mode == "Hand Maze")
            {
                int row = i / 8, col = i % 8;
                bool wall = row % 2 == 1 && col != (row % 4 == 1 ? 7 : 0);
                obj.transform.localScale = new Vector3(0.055f, wall ? 0.045f : 0.005f, 0.055f);
                CreativeTools.Paint(obj.GetComponent<Renderer>(), wall ? Color.red : Color.gray);
            }
        }
        if (Mode == "Laser Harp")
        {
            var obj = new GameObject("ChudOS Laser Harp Audio"); Objects.Add(obj); audio = obj.AddComponent<AudioSource>(); audio.spatialBlend = 0;
            for (int n = 0; n < 8; n++)
            {
                float frequency = 261.63f * Mathf.Pow(2f, n / 12f); var data = new float[11025];
                for (int i = 0; i < data.Length; i++) data[i] = Mathf.Sin(i * Mathf.PI * 2f * frequency / 22050f) * Mathf.Exp(-i / 4000f) * 0.15f;
                var clip = AudioClip.Create("Harp " + n, data.Length, 1, 22050, false); clip.SetData(data, 0); notes.Add(clip);
            }
        }
    }
    protected override void Tick()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        Vector3 hand = CreativeTools.Right.position, handVelocity = (hand - priorHand) / Mathf.Max(0.001f, Time.deltaTime); priorHand = hand;
        if (Mode == "Laser Harp")
        {
            int selected = -1;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i]; piece.position = origin + Vector3.right * ((i - 3.5f) * 0.07f); piece.localScale = new Vector3(0.008f, 0.5f, 0.008f);
                if (Mathf.Abs(hand.x - piece.position.x) < 0.025f && Mathf.Abs(hand.z - piece.position.z) < 0.08f && Mathf.Abs(hand.y - piece.position.y) < 0.25f) selected = i;
            }
            if (selected >= 0 && selected != activeNote) { audio!.PlayOneShot(notes[selected]); score++; }
            activeNote = selected;
        }
        if (Mode == "Tetherball")
        {
            Vector3 anchor = CreativeTools.Left.position + Vector3.up * 0.3f;
            var ball = pieces[0];
            if ((ball.position - hand).sqrMagnitude < 0.01f) velocity += Vector3.ClampMagnitude(handVelocity, 5f) * dt * 30f;
            velocity += Physics.gravity * dt;
            Vector3 nextPoint = ball.position + velocity * dt, delta = nextPoint - anchor;
            if (delta.magnitude > 0.5f) { nextPoint = anchor + delta.normalized * 0.5f; velocity = Vector3.ProjectOnPlane(velocity, delta.normalized); }
            ball.position = nextPoint; velocity *= Mathf.Exp(-0.3f * dt);
        }
        if (Mode == "Gravity Billiards")
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                Vector3 v = velocities[i]; var ball = pieces[i];
                if ((ball.position - hand).sqrMagnitude < 0.01f) v += Vector3.ProjectOnPlane(Vector3.ClampMagnitude(handVelocity, 3f), Vector3.up) * dt * 10f;
                if (LG) v += Vector3.ProjectOnPlane(CreativeTools.Left.position - ball.position, Vector3.up).normalized * dt;
                Vector3 point = ball.position + v * dt; point.y = origin.y;
                Vector3 local = point - origin;
                if (Mathf.Abs(local.x) > 0.3f) { local.x = Mathf.Clamp(local.x, -0.3f, 0.3f); v.x *= -0.8f; }
                if (Mathf.Abs(local.z) > 0.3f) { local.z = Mathf.Clamp(local.z, -0.3f, 0.3f); v.z *= -0.8f; }
                ball.position = origin + local; velocities[i] = v * Mathf.Exp(-1.2f * dt);
            }
            for (int i = 0; i < pieces.Count; i++) for (int j = i + 1; j < pieces.Count; j++)
            {
                Vector3 delta = pieces[j].position - pieces[i].position;
                if (delta.sqrMagnitude < 0.001225f && delta.sqrMagnitude > 0.000001f)
                {
                    Vector3 n = delta.normalized; float impulse = Vector3.Dot(velocities[i] - velocities[j], n); if (impulse > 0) { velocities[i] -= n * impulse; velocities[j] += n * impulse; score++; }
                }
            }
        }
        if (Mode == "Domino Puzzle Challenges")
        {
            if (domino == 0 && (hand - pieces[0].position).sqrMagnitude < 0.01f) { domino = 1; next = Time.unscaledTime; }
            if (domino > 0 && Time.unscaledTime >= next && domino <= pieces.Count)
            {
                pieces[domino - 1].rotation = Quaternion.Euler(0, 0, -75f); domino++; score++; next = Time.unscaledTime + 0.12f;
            }
            status = domino > pieces.Count ? "Chain complete in " + (Time.unscaledTime - started).ToString("F1") + "s. Reset for another attempt." : "Touch the first domino to start the timed chain.";
        }
        if (Mode == "Hand Maze")
        {
            Vector3 delta = hand - origin; int x = Mathf.RoundToInt(delta.x / 0.06f), row = Mathf.RoundToInt(delta.z / 0.06f);
            if (x >= 0 && x < 8 && row >= 0 && row < 8 && Mathf.Abs(delta.y) < 0.08f)
            {
                bool wall = row % 2 == 1 && x != (row % 4 == 1 ? 7 : 0);
                if (wall) { status = "Wall touched — start again at the first cell."; score = 0; }
                else { score = Math.Max(score, row * 8 + x); if (row == 7 && x == 0) status = "Maze completed."; }
            }
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status); MenuHelper.Label("Score: " + score);
        if (MenuHelper.Button("Reset At Current Position")) { score = 0; domino = 0; started = Time.unscaledTime; origin = CreativeTools.Position + CreativeTools.Head.forward * 0.7f; origin.y = CreativeTools.Head.position.y - 0.4f; for (int i = 0; i < pieces.Count; i++) { pieces[i].SetPositionAndRotation(origin + new Vector3(i % 8 * 0.06f, 0, i / 8 * 0.06f), Quaternion.identity); velocities[i] = Vector3.zero; } }
        GUI.DragWindow();
    }
    protected override void Cleanup() { foreach (var note in notes) Destroy(note); base.Cleanup(); }
    private static readonly string[] Modes = { "Gravity Billiards", "Laser Harp", "Domino Puzzle Challenges", "Hand Maze", "Tetherball" };
    [MenuButton("Gravity Billiards", ButtonType.Toggle, Category = "Fun", Order = 2300, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive practice game using your hands; no room events are sent.")]
    public static void Start0() => Enable<PracticeGames>("Gravity Billiards");
    [MenuDisable("Gravity Billiards")]
    public static void Stop0() => Disable("Gravity Billiards");
    [MenuButton("Laser Harp", ButtonType.Toggle, Category = "Fun", Order = 2301, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive practice game using your hands; no room events are sent.")]
    public static void Start1() => Enable<PracticeGames>("Laser Harp");
    [MenuDisable("Laser Harp")]
    public static void Stop1() => Disable("Laser Harp");
    [MenuButton("Domino Puzzle Challenges", ButtonType.Toggle, Category = "Fun", Order = 2302, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive practice game using your hands; no room events are sent.")]
    public static void Start2() => Enable<PracticeGames>("Domino Puzzle Challenges");
    [MenuDisable("Domino Puzzle Challenges")]
    public static void Stop2() => Disable("Domino Puzzle Challenges");
    [MenuButton("Hand Maze", ButtonType.Toggle, Category = "Fun", Order = 2303, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive practice game using your hands; no room events are sent.")]
    public static void Start3() => Enable<PracticeGames>("Hand Maze");
    [MenuDisable("Hand Maze")]
    public static void Stop3() => Disable("Hand Maze");
    [MenuButton("Tetherball", ButtonType.Toggle, Category = "Fun", Order = 2304, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive practice game using your hands; no room events are sent.")]
    public static void Start4() => Enable<PracticeGames>("Tetherball");
    [MenuDisable("Tetherball")]
    public static void Stop4() => Disable("Tetherball");
}
