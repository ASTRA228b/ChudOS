// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Expansion;

internal sealed class PocketArcade : ExpansionWindowFeature
{
    private Vector3 origin, ball, velocity, previousHand;
    private Quaternion rotation;
    private Transform? model, paddle;
    private readonly List<Transform> targets = new();
    private TextMesh? scoreLabel;
    private int score, shots, mole, shownScore = -1;
    private float lastHit, nextMole, started;
    private bool launchHeld, resetHeld;
    protected override void Setup()
    {
        OpenWindow(894300 + Array.IndexOf(Modes, Mode), Mode);
        rotation = Quaternion.LookRotation(Forward);
        origin = Floor(.9f) + Vector3.up * .65f;
        Make("Table", PrimitiveType.Cube, Vector3.zero, new Vector3(1.2f, .025f, 1.8f));
        scoreLabel = Label("Score: 0", World(new Vector3(0, .3f, .95f)), .013f);
        scoreLabel.transform.rotation = rotation;
        if (Mode == "Whack-a-Mole")
        {
            for (int i = 0; i < 6; i++) targets.Add(Make("Mole", PrimitiveType.Sphere, new Vector3((i % 3 - 1) * .3f, -.09f, (i / 3 - .5f) * .6f), Vector3.one * .13f));
        }
        else
        {
            model = Make("Ball", PrimitiveType.Sphere, Vector3.up * .06f, Vector3.one * .065f);
            if (Mode == "Pinball Table")
                for (int i = 0; i < 5; i++) targets.Add(Make("Bumper", PrimitiveType.Cylinder, new Vector3(Mathf.Sin(i * 2.4f) * .38f, .06f, .1f + i * .13f), new Vector3(.12f, .06f, .12f)));
            else if (Mode == "Skeeball")
                for (int i = 0; i < 3; i++) targets.Add(Make("Scoring Hole", PrimitiveType.Cylinder, new Vector3((i - 1) * .3f, .035f, .65f), new Vector3(.17f, .008f, .17f)));
            else if (Mode == "Shuffleboard")
                for (int i = 0; i < 3; i++) Make("Scoring Band", PrimitiveType.Cube, new Vector3(0, .018f, .3f + i * .2f), new Vector3(1.1f, .006f, .008f));
            else paddle = Make("Practice Paddle", PrimitiveType.Cube, new Vector3(0, .15f, .8f), new Vector3(.25f, .18f, .025f));
        }
        previousHand = CreativeTools.Right.position;
        ResetBall(); started = Time.unscaledTime;
    }
    private Vector3 World(Vector3 point) => origin + rotation * point;
    private Transform Make(string name, PrimitiveType type, Vector3 position, Vector3 scale)
    {
        var item = Shape(name, type, World(position), scale).transform; item.rotation = rotation; return item;
    }
    private void ResetBall() { ball = new Vector3(0, .06f, -.7f); velocity = Vector3.zero; if (model != null) model.position = World(ball); }
    protected override void Tick()
    {
        bool fire = !ChudOS.Core.Main.IsMenuOpen && (A || InputLib.RightTrigger);
        if (CreativeTools.Pressed(fire, ref launchHeld) && Mode != "Whack-a-Mole")
        { ResetBall(); velocity = Mode == "Table Tennis" ? new Vector3(0, 1.8f, 2.2f) : new Vector3(0, 0, Mode == "Shuffleboard" ? 1.3f : 2.3f); shots++; }
        if (CreativeTools.Pressed(B, ref resetHeld)) { score = shots = 0; ResetBall(); }
        float now = Time.unscaledTime;
        if (Mode == "Whack-a-Mole")
        {
            if (now >= nextMole)
            {
                mole = UnityEngine.Random.Range(0, targets.Count); nextMole = now + Mathf.Max(.45f, 1.5f - score * .03f);
                for (int i = 0; i < targets.Count; i++) targets[i].position = World(new Vector3((i % 3 - 1) * .3f, i == mole ? .1f : -.09f, (i / 3 - .5f) * .6f));
            }
            if (now - lastHit > .2f && Mathf.Min(Vector3.Distance(CreativeTools.Left.position, targets[mole].position), Vector3.Distance(CreativeTools.Right.position, targets[mole].position)) < .13f)
            { score++; lastHit = now; nextMole = now; }
        }
        else if (model != null && now - lastHit > .15f && Vector3.Distance(CreativeTools.Right.position, model.position) < .13f)
        {
            var handVelocity = (CreativeTools.Right.position - previousHand) / Mathf.Max(.001f, Time.unscaledDeltaTime);
            velocity = Quaternion.Inverse(rotation) * Vector3.ClampMagnitude(handVelocity, 5f);
            if (Mode != "Table Tennis") { velocity.y = 0; velocity.z = Mathf.Max(.3f, velocity.z); }
            lastHit = now;
        }
        previousHand = CreativeTools.Right.position;
        if (scoreLabel != null && shownScore != score) { shownScore = score; scoreLabel.text = "Score: " + score; }
    }
    protected override void PhysicsTick()
    {
        if (model == null) return;
        float dt = Mathf.Min(Time.fixedDeltaTime, .04f);
        if (Mode == "Pinball Table") velocity.z -= .8f * dt;
        if (Mode == "Table Tennis") velocity.y -= 4f * dt;
        else velocity *= Mathf.Exp(-(Mode == "Shuffleboard" ? .85f : .15f) * dt);
        ball += velocity * dt;
        if (Mathf.Abs(ball.x) > .54f) { ball.x = Mathf.Sign(ball.x) * .54f; velocity.x *= -.85f; }
        if (Mode == "Table Tennis")
        {
            if (ball.y < .055f && ball.z is > -.9f and < .9f) { ball.y = .055f; velocity.y = Mathf.Abs(velocity.y) * .85f; }
            if (paddle != null) paddle.position = World(new Vector3(Mathf.Clamp(ball.x, -.45f, .45f), .15f, .8f));
            if (ball.z > .76f && ball.y is > .02f and < .4f && velocity.z > 0) { velocity = new Vector3(UnityEngine.Random.Range(-.4f, .4f), 1.5f, -2f); score++; }
        }
        else if (Mode == "Pinball Table")
        {
            foreach (var target in targets)
            {
                var delta = ball - Quaternion.Inverse(rotation) * (target.position - origin); delta.y = 0;
                if (delta.sqrMagnitude < .015f && delta.sqrMagnitude > .00001f)
                { ball += delta.normalized * .04f; velocity = Vector3.Reflect(velocity, delta.normalized) * 1.05f; score += 10; }
            }
            if (ball.z < -.4f && (InputLib.LeftTrigger || InputLib.RightTrigger || A)) velocity.z += 4f * dt;
            if (ball.z > .82f) { ball.z = .82f; velocity.z = -Mathf.Abs(velocity.z); }
        }
        else if (Mode == "Skeeball" && ball.z > .55f)
        {
            int hole = Mathf.RoundToInt(ball.x / .3f) + 1;
            if (hole is >= 0 and < 3 && Mathf.Abs(ball.x - (hole - 1) * .3f) < .1f) score += hole == 1 ? 50 : 20;
            ResetBall();
        }
        else if (Mode == "Shuffleboard" && velocity.sqrMagnitude < .002f && ball.z > -.6f)
        { score += ball.z > .7f ? 30 : ball.z > .5f ? 20 : ball.z > .3f ? 10 : 0; ResetBall(); }
        if (ball.z < -1f || ball.z > 1.05f || ball.y < -.3f) ResetBall();
        model.position = World(ball);
    }
    protected override void Window(int id)
    {
        MenuHelper.Label("Local practice | Score " + score + " | Throws " + shots);
        MenuHelper.Label(Mode == "Whack-a-Mole" ? "Touch the raised mole with either hand." : "A / Space / RT serves. Swing your right hand to hit the ball. R / B resets.");
        if (MenuHelper.Button("Serve")) { ResetBall(); velocity = new Vector3(0, Mode == "Table Tennis" ? 1.8f : 0f, 2f); shots++; }
        if (MenuHelper.Button("Reset Score")) { score = shots = 0; ResetBall(); }
        GUI.DragWindow();
    }
    private static readonly string[] Modes = { "Pinball Table", "Table Tennis", "Shuffleboard", "Skeeball", "Whack-a-Mole" };
    [MenuButton("Pinball Table", ButtonType.Toggle, Category = "Fun", Order = 3500, runOption = RunOption.Once, Description = "Local pinball with bumpers, a sloped playfield, trigger flippers and scoring.")]
    public static void StartPinball() => Enable<PocketArcade>("Pinball Table");
    [MenuDisable("Pinball Table")] public static void StopPinball() => Disable("Pinball Table");
    [MenuButton("Table Tennis", ButtonType.Toggle, Category = "Fun", Order = 3501, runOption = RunOption.Once, Description = "Local table tennis against a practice paddle; hand swings return the ball.")]
    public static void StartTennis() => Enable<PocketArcade>("Table Tennis");
    [MenuDisable("Table Tennis")] public static void StopTennis() => Disable("Table Tennis");
    [MenuButton("Shuffleboard", ButtonType.Toggle, Category = "Fun", Order = 3502, runOption = RunOption.Once, Description = "Slide a puck into scored zones with measured hand impulses.")]
    public static void StartShuffleboard() => Enable<PocketArcade>("Shuffleboard");
    [MenuDisable("Shuffleboard")] public static void StopShuffleboard() => Disable("Shuffleboard");
    [MenuButton("Skeeball", ButtonType.Toggle, Category = "Fun", Order = 3503, runOption = RunOption.Once, Description = "Roll a local ball into three scoring pockets.")]
    public static void StartSkeeball() => Enable<PocketArcade>("Skeeball");
    [MenuDisable("Skeeball")] public static void StopSkeeball() => Disable("Skeeball");
    [MenuButton("Whack-a-Mole", ButtonType.Toggle, Category = "Fun", Order = 3504, runOption = RunOption.Once, Description = "Hit raised targets with either hand; targets accelerate as your score increases.")]
    public static void StartMoles() => Enable<PocketArcade>("Whack-a-Mole");
    [MenuDisable("Whack-a-Mole")] public static void StopMoles() => Disable("Whack-a-Mole");
}
