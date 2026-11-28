// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using GorillaTagScripts;
using Photon.Pun;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class BuilderTools : ExpansionWindowFeature
{
    private readonly Queue<(BuilderBlockLib.BlockShot Shot, int? Type)> pending = new();
    private float next;
    private bool pressed;
    private BuilderPiece? selected;
    private string status = "Aim at a block to select it, or a surface to place it.";
    protected override void Setup() { OpenWindow(871500 + Array.IndexOf(Modes, Mode), Mode); PortTools.ClaimPointer(Mode); }
    protected override void Tick()
    {
        if (!ExperimentalRoomGuard.Allowed()) { Unavailable("requires a private MODDED room while the room guard is enabled."); return; }
        if (pending.Count > 0 && Time.unscaledTime >= next)
        {
            var step = pending.Peek(); var shot = step.Shot;
            if (BuilderBlockLib.TrySpawn(shot.Position, shot.Rotation, shot.Velocity, shot.AngularVelocity, step.Type)) pending.Dequeue();
            next = Time.unscaledTime + 0.25f;
            status = "Queued blocks: " + pending.Count;
        }
        if (Mode == "Builder Blueprint Workshop") return;
        bool hit = GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out var point);
        if (!CreativeTools.Pressed(hit, ref pressed)) return;
        var block = GunLib.LastHit.collider != null ? GunLib.LastHit.collider.GetComponentInParent<BuilderPiece>() : null;
        if (block != null) { BuilderBlockLib.TrySelectPiece(block); selected = block; }
        if (Mode == "Block Edit Gun") return;
        if (pending.Count > 0) return;
        Vector3 origin = CreativeTools.Position - Vector3.up * 0.4f, direction = Vector3.ProjectOnPlane(point - origin, Vector3.up).normalized;
        if (direction.sqrMagnitude < 0.01f) direction = CreativeTools.Right.forward;
        Quaternion rotation = Quaternion.LookRotation(direction);
        int count = Mode == "Place Block Gun" ? 1 : Mode == "Block Wall Builder" ? 20 : 16;
        for (int i = 0; i < count; i++)
        {
            Vector3 at = Mode switch
            {
                "Block Wall Builder" => point + Vector3.up * ((i / 5) * 0.18f) + CreativeTools.Right.right * ((i % 5 - 2) * 0.18f),
                "Block Bridge Builder" => Vector3.Lerp(origin, point, (i + 1f) / count),
                "Block Stair Builder" => origin + direction * ((i + 1) * 0.2f) + Vector3.up * ((i + 1) * 0.09f),
                _ => point + Vector3.up * 0.06f
            };
            pending.Enqueue((new BuilderBlockLib.BlockShot(at, rotation, Vector3.zero, Vector3.zero), null));
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status);
        if (MenuHelper.Button("Cancel Pending Build")) pending.Clear();
        if (Mode == "Builder Blueprint Workshop")
        {
            if (MenuHelper.Button("Save Table Blueprint")) Save();
            if (MenuHelper.Button("Build Saved Blueprint")) Preview();
            MenuHelper.Label("Saved blueprints are local; rebuilding queues at most 128 blocks without overwriting server save slots.");
        }
        if (Mode == "Block Edit Gun" && selected != null && BuilderBlockLib.TryGetTable(out var table))
        {
            MenuHelper.Label(selected.name);
            if (MenuHelper.Button("Move To Right Hand") && selected.CanPlayerGrabPiece(PhotonNetwork.LocalPlayer.ActorNumber, selected.transform.position))
            {
                table.builderNetworking.RequestGrabPiece(selected, false, Vector3.zero, Quaternion.identity);
                table.builderNetworking.RequestDropPiece(selected, CreativeTools.Right.position, CreativeTools.Right.rotation, Vector3.zero, Vector3.zero);
            }
            if (MenuHelper.Button("Recycle Selected Block") && PhotonNetwork.IsMasterClient)
                table.builderNetworking.RequestRecyclePiece(selected.pieceId, selected.transform.position, selected.transform.rotation, true, -1);
        }
        GUI.DragWindow();
    }
    private string BlueprintPath => Path.Combine(FileManager.RootFolder, "BuilderBlueprint.json");
    private sealed class BlueprintPiece
    {
        public int Type;
        public float[] Position = Array.Empty<float>(), Rotation = Array.Empty<float>();
    }
    private void Save()
    {
        if (!BuilderBlockLib.TryGetTable(out var table)) { status = "Enter a ready build zone."; return; }
        var pieces = table.pieces.Where(p => p != null && !p.isBuiltIntoTable).Take(128).Select(p => new BlueprintPiece { Type = p.pieceType, Position = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z }, Rotation = new[] { p.transform.rotation.x, p.transform.rotation.y, p.transform.rotation.z, p.transform.rotation.w } }).ToArray();
        File.WriteAllText(BlueprintPath, Newtonsoft.Json.JsonConvert.SerializeObject(pieces)); status = "Saved " + pieces.Length + " blocks to " + BlueprintPath;
    }
    private void Preview()
    {
        if (!File.Exists(BlueprintPath)) { status = "Save a blueprint first."; return; }
        if (!ExperimentalRoomGuard.Allowed(true)) { status = "Building a saved blueprint requires the room master and room guard conditions."; return; }
        if (new FileInfo(BlueprintPath).Length > 131072) { status = "Blueprint is too large."; return; }
        var pieces = Newtonsoft.Json.JsonConvert.DeserializeObject<BlueprintPiece[]>(File.ReadAllText(BlueprintPath));
        if (pieces == null || pieces.Length > 128) return;
        pending.Clear();
        foreach (var piece in pieces)
        {
            if (piece.Position.Length != 3 || piece.Rotation.Length != 4 || piece.Type < 0) continue;
            var point = new Vector3(piece.Position[0], piece.Position[1], piece.Position[2]);
            var rotation = new Quaternion(piece.Rotation[0], piece.Rotation[1], piece.Rotation[2], piece.Rotation[3]);
            if (!ChudOS.Mods.Safety.NetworkSafety.Finite(point) || point.sqrMagnitude > 100000000f || piece.Rotation.Any(f => !ChudOS.Mods.Safety.NetworkSafety.Finite(f))) continue;
            pending.Enqueue((new BuilderBlockLib.BlockShot(point, rotation.normalized, Vector3.zero, Vector3.zero), piece.Type));
        }
        status = "Queued " + pending.Count + " blueprint blocks.";
    }
    protected override void Cleanup() { pending.Clear(); selected = null; GunLib.Hide(); base.Cleanup(); }
    private static readonly string[] Modes = { "Place Block Gun", "Block Wall Builder", "Block Bridge Builder", "Block Stair Builder", "Block Edit Gun", "Builder Blueprint Workshop" };
    [MenuButton("Place Block Gun", ButtonType.Toggle, Category = "OP", Order = 1200, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start0() => Enable<BuilderTools>("Place Block Gun");
    [MenuDisable("Place Block Gun")]
    public static void Stop0() => Disable("Place Block Gun");
    [MenuButton("Block Wall Builder", ButtonType.Toggle, Category = "OP", Order = 1201, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start1() => Enable<BuilderTools>("Block Wall Builder");
    [MenuDisable("Block Wall Builder")]
    public static void Stop1() => Disable("Block Wall Builder");
    [MenuButton("Block Bridge Builder", ButtonType.Toggle, Category = "OP", Order = 1202, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start2() => Enable<BuilderTools>("Block Bridge Builder");
    [MenuDisable("Block Bridge Builder")]
    public static void Stop2() => Disable("Block Bridge Builder");
    [MenuButton("Block Stair Builder", ButtonType.Toggle, Category = "OP", Order = 1203, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start3() => Enable<BuilderTools>("Block Stair Builder");
    [MenuDisable("Block Stair Builder")]
    public static void Stop3() => Disable("Block Stair Builder");
    [MenuButton("Block Edit Gun", ButtonType.Toggle, Category = "OP", Order = 1204, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start4() => Enable<BuilderTools>("Block Edit Gun");
    [MenuDisable("Block Edit Gun")]
    public static void Stop4() => Disable("Block Edit Gun");
    [MenuButton("Builder Blueprint Workshop", ButtonType.Toggle, Category = "OP", Order = 1205, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Native Monke Blocks tool with a bounded build queue and experimental room guard.")]
    public static void Start5() => Enable<BuilderTools>("Builder Blueprint Workshop");
    [MenuDisable("Builder Blueprint Workshop")]
    public static void Stop5() => Disable("Builder Blueprint Workshop");
}
