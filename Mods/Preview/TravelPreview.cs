// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Mods.Movement;
using GorillaLocomotion;
using GorillaLocomotion.Swimming;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class TravelPreview : PreviewFeature
{
    private float speed = 5f, compression, depth = .3f, scan;
    private Vector3 pivot, lastVelocity;
    private readonly List<Vector3> rail = new();
    private readonly List<Vector3> curve = new();
    private readonly Dictionary<int, (Vector3 position, float time, Vector3 velocity)> motion = new();
    private Transform? boardVisual, canopy;
    private LineRenderer? guide;
    private WaterVolume[] water = Array.Empty<WaterVolume>();
    private GliderHoldable[] gliders = Array.Empty<GliderHoldable>();
    private int segment;
    private bool attached;
    private bool gliderHeld;
    private float nextHold;
    protected override void Setup()
    {
        Open();
        guide = Line(Mode, 2);
        lastVelocity = CreativeTools.Body.linearVelocity;
        if (Mode == "Balance Board Locomotion")
            boardVisual = Shape("Balance Board", PrimitiveType.Cube, CreativeTools.Position, new Vector3(.6f, .04f, .3f)).transform;
        if (Mode == "Brake Parachute")
            canopy = Shape("Parachute Canopy", PrimitiveType.Sphere, CreativeTools.Position, new Vector3(1.2f, .15f, 1.2f)).transform;
    }

    protected override void Tick()
    {
        if (Mode == "Magnetic Rail Grind" && PickSurface(out var point, out _))
        {
            if (rail.Count < 32)
            {
                rail.Add(point + Vector3.up * .5f);
                RebuildRail();
            }
        }

        if (Mode == "Foot Pivot Turning" && Edge(A))
            pivot = CreativeTools.Position - Vector3.up * .3f;
        if (Time.unscaledTime > scan)
        {
            scan = Time.unscaledTime + 2f;
            if (Mode == "Buoyancy Vest")
                water = UnityEngine.Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None);
            if (Mode == "Glider Stall Recovery")
                gliders = UnityEngine.Object.FindObjectsByType<GliderHoldable>(FindObjectsSortMode.None);
        }

        if (Mode == "Pogo Stick")
        {
            guide!.SetPosition(0, CreativeTools.Right.position);
            guide.SetPosition(1, CreativeTools.Right.position - CreativeTools.Right.up * .8f);
        }

        if (Mode == "Glider Stall Recovery" && Time.unscaledTime > nextHold)
        {
            nextHold = Time.unscaledTime + .2f;
            gliderHeld = false;
            foreach (var glider in gliders)
                if (glider != null && glider.isActiveAndEnabled && HeldGlider(glider))
                {
                    gliderHeld = true;
                    break;
                }
        }

        if (boardVisual != null)
        {
            boardVisual.position = CreativeTools.Position - Vector3.up * .35f;
            boardVisual.rotation = CreativeTools.Left.rotation;
        }

        if (canopy != null)
        {
            canopy.position = CreativeTools.Head.position + Vector3.up;
            canopy.gameObject.SetActive(A || InputLib.RightTrigger);
        }

        if (Mode == "Slipstream Drafting")
            foreach (var rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isLocal || rig.Creator == null)
                    continue;
                int actor = rig.Creator.ActorNumber;
                var p = rig.transform.position;
                if (!motion.TryGetValue(actor, out var old))
                    motion[actor] = (p, Time.time, Vector3.zero);
                else if (Time.time - old.time > .15f)
                    motion[actor] = (p, Time.time, Vector3.ClampMagnitude((p - old.position) / (Time.time - old.time), 15));
            }
    }

    protected override void PhysicsTick()
    {
        if (ChudOS.Core.Main.IsMenuOpen)
            return;
        var body = CreativeTools.Body;
        var v = body.linearVelocity;
        float dt = Mathf.Min(.04f, Time.fixedDeltaTime);
        bool grounded = CreativeTools.Ground(out var ground);
        bool held = A || InputLib.RightTrigger;
        switch (Mode)
        {
            case "Hoverboard Cruise Control":
                Status = GTPlayer.Instance.enableHoverMode ? "Hold A / Space to cruise; release to cancel" : "Equip a native hoverboard";
                if (held && GTPlayer.Instance.enableHoverMode)
                {
                    var flat = Vector3.ProjectOnPlane(v, Vector3.up);
                    var desired = (flat.sqrMagnitude > .1f ? flat.normalized : Forward) * speed;
                    v += Vector3.ClampMagnitude(desired - flat, dt * 4f);
                }

                break;
            case "Hoverboard Drift Assist":
                Status = "Native hoverboard: A / Space drifts; release restores traction";
                if (GTPlayer.Instance.enableHoverMode)
                {
                    var lateral = Vector3.Project(v, CreativeTools.Head.right);
                    v -= lateral * Mathf.Clamp01(dt * (held ? .3f : 7f));
                    if (held)
                        v += CreativeTools.Head.right * dt * Amount * 3f;
                }

                break;
            case "Glider Stall Recovery":
                bool equipped = gliderHeld;
                Status = equipped ? "Hold A / Space during a low-speed descent" : "Hold a loaded native glider";
                if (equipped && held && !grounded && v.y < -1f && Vector3.ProjectOnPlane(v, Vector3.up).magnitude < 3f)
                    v += (Forward * 4f + Vector3.up * 3f) * dt;
                break;
            case "Pogo Stick":
                if (held && Physics.Raycast(CreativeTools.Right.position, -CreativeTools.Right.up, out var contact, .9f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    compression = Mathf.Clamp01(compression + dt * 2f);
                else if (!held && compression > 0)
                {
                    if (grounded)
                        v += (Vector3.up + Forward * .25f) * (3f + compression * 5f);
                    compression = 0;
                }

                Status = "Hold A / Space with stick touching ground, release to hop";
                break;
            case "Momentum Redirector":
                if (held)
                {
                    float magnitude = Mathf.Min(v.magnitude, 12f);
                    v = Vector3.RotateTowards(v, CreativeTools.Right.forward * magnitude, dt * (1 + Amount * 4), 0);
                }

                break;
            case "Brake Parachute":
                if (held && !grounded && v.y < 0)
                    v += (-v * .9f + Vector3.up * Mathf.Min(8f, -v.y) + Forward * Amount) * dt;
                break;
            case "Balance Board Locomotion":
                if (grounded && held)
                {
                    var tilt = Vector3.ProjectOnPlane(CreativeTools.Left.up, Vector3.up);
                    v += (Vector3.ClampMagnitude(tilt, .7f) * 6f - Vector3.ProjectOnPlane(v, Vector3.up) * .4f) * dt;
                }

                break;
            case "Magnetic Rail Grind":
                if (!held)
                    attached = false;
                if (held && curve.Count > 1)
                {
                    if (!attached)
                    {
                        segment = 0;
                        float best = 4f;
                        for (int i = 0; i < curve.Count - 1; i++)
                        {
                            float d = (curve[i] - CreativeTools.Position).sqrMagnitude;
                            if (d < best)
                            {
                                best = d;
                                segment = i;
                                attached = true;
                            }
                        }
                    }

                    if (attached)
                    {
                        Vector3 target = curve[segment + 1], delta = target - CreativeTools.Position;
                        if (delta.magnitude < .25f && segment < curve.Count - 2)
                            segment++;
                        v = Vector3.ClampMagnitude(delta * 6f, speed);
                    }
                }

                break;
            case "Slipstream Drafting":
                Status = "Hold A / Space; only peers publishing draft consent qualify";
                if (held)
                    foreach (var rig in VRRigCache.ActiveRigs)
                    {
                        if (rig == null || rig.isLocal || !Consent(rig, "chudos.draft.v1"))
                            continue;
                        if (!motion.TryGetValue(rig.Creator.ActorNumber, out var sample) || sample.velocity.magnitude < 1 || Time.time - sample.time > .5f)
                            continue;
                        var delta = rig.transform.position - CreativeTools.Position;
                        if (delta.magnitude is> .5f and < 4f && Vector3.Dot(delta.normalized, Forward) > .85f && Vector3.Dot(rig.transform.forward, Forward) > .8f)
                        {
                            v += Forward * dt;
                            break;
                        }
                    }

                break;
            case "Buoyancy Vest":
                if (held)
                    foreach (var volume in water)
                    {
                        if (volume == null || !volume.isActiveAndEnabled || volume.volumeColliders == null)
                            continue;
                        bool inside = false;
                        foreach (var c in volume.volumeColliders)
                            if (c != null && c.enabled && c.bounds.Contains(CreativeTools.Position) && !(c is MeshCollider mesh && !mesh.convex) && (c.ClosestPoint(CreativeTools.Position) - CreativeTools.Position).sqrMagnitude < .0001f)
                                inside = true;
                        if (inside && volume.GetSurfaceQueryForPoint(CreativeTools.Position, out var surface, false) && CreativeTools.Finite(surface.surfacePoint))
                        {
                            v.y += Mathf.Clamp((surface.surfacePoint.y - depth - CreativeTools.Position.y) * 8 - v.y * 2, -10, 12) * dt;
                            break;
                        }
                    }

                break;
            case "Foot Pivot Turning":
                if (held && pivot != Vector3.zero && grounded)
                {
                    var q = Quaternion.AngleAxis((LG ? -1f : 1f) * 45f * dt, Vector3.up);
                    body.MovePosition(pivot + q * (body.position - pivot));
                    body.MoveRotation(q * body.rotation);
                }

                break;
            case "Collision Rebound Controller":
                if (held && Physics.SphereCast(body.position, .15f, lastVelocity.normalized, out var hit, .35f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) && Vector3.Dot(lastVelocity, hit.normal) < -1f)
                    v = Vector3.Reflect(lastVelocity, hit.normal) * (.4f + Amount * .5f);
                break;
        }

        if (v != body.linearVelocity)
            body.linearVelocity = Vector3.ClampMagnitude(v, 15f);
        lastVelocity = body.linearVelocity;
    }

    protected override void Panel()
    {
        Text("Hold A / Space to apply; release to cancel. Local movement.");
        Amount = Slider("Strength", Amount, 0, 1);
        speed = Slider("Speed cap", speed, 1, 10);
        if (Mode == "Buoyancy Vest")
            depth = Slider("Depth", depth, .1f, 2f);
        if (Mode == "Magnetic Rail Grind")
        {
            Text("Gun selects rail points; A / Space attaches near a point.");
            if (Button("Clear rail"))
            {
                rail.Clear();
                curve.Clear();
                guide!.positionCount = 0;
                attached = false;
            }
        }

        if (Mode == "Slipstream Drafting" && Photon.Pun.PhotonNetwork.InRoom && Button("Toggle my draft consent"))
        {
            var p = Photon.Pun.PhotonNetwork.LocalPlayer;
            bool old = p.CustomProperties.TryGetValue("chudos.draft.v1", out var value) && Equals(value, true);
            p.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { "chudos.draft.v1", !old } });
        }
    }

    private static readonly System.Reflection.FieldInfo? LeftHold = typeof(GliderHoldable).GetField("leftHold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    private static readonly System.Reflection.FieldInfo? RightHold = typeof(GliderHoldable).GetField("rightHold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    private static bool HeldGlider(GliderHoldable glider)
    {
        return LocalHold(LeftHold?.GetValue(glider)) || LocalHold(RightHold?.GetValue(glider));
    }

    private static bool LocalHold(object? hold)
    {
        if (hold == null)
            return false;
        var type = hold.GetType();
        if (type.GetField("active")?.GetValue(hold)is not true)
            return false;
        var hand = type.GetField("transform")?.GetValue(hold) as Transform;
        return hand == CreativeTools.Left || hand == CreativeTools.Right || hand == GorillaTagger.Instance.leftHandTransform || hand == GorillaTagger.Instance.rightHandTransform;
    }

    private void RebuildRail()
    {
        curve.Clear();
        for (int i = 0; i < rail.Count - 1; i++)
        {
            Vector3 a = rail[Math.Max(0, i - 1)], b = rail[i], c = rail[i + 1], d = rail[Math.Min(rail.Count - 1, i + 2)];
            for (int step = 0; step < 6; step++)
            {
                float t = step / 6f;
                curve.Add(.5f * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t));
            }
        }

        if (rail.Count > 0)
            curve.Add(rail[^1]);
        guide!.positionCount = curve.Count;
        guide.SetPositions(curve.ToArray());
        attached = false;
    }

    protected override void Cleanup()
    {
        if (Mode == "Slipstream Drafting" && Photon.Pun.PhotonNetwork.InRoom)
            Photon.Pun.PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { "chudos.draft.v1", null } });
        base.Cleanup();
    }
}
