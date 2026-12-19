// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Mods.Movement;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class RangePreview : PreviewFeature
{
    private Transform? ball, preview;
    private Vector3 velocity, start;
    private readonly List<Transform> targets = new();
    private readonly List<Vector3> history = new();
    private readonly List<Vector3> replay = new();
    private LineRenderer? trail;
    private float elapsed, launched;
    private int gate, score, bounces, required = 1;
    private bool flying, playReplay;
    private Vector3 launchVelocity;
    private SlingshotProjectile? observed;
    private Vector3 observedStart, observedVelocity;
    private float observedTime, observedGravity;
    private int observedToken;
    protected override void Setup()
    {
        Open();
        ball = Shape("Training Ball", PrimitiveType.Sphere, CreativeTools.Right.position, Vector3.one * .07f).transform;
        trail = Line("Training Path", 2);
        Status = "Local training simulation; native launches are separate and never score simulated hits.";
    }

    protected override void Tick()
    {
        ProjectileCatalog.Tick();
        if (observed != null)
        {
            if (!observed.gameObject.activeInHierarchy || observed.myProjectileCount != observedToken || Time.time - observedTime > 8)
                observed = null;
            else
            {
                float t = Time.time - observedTime;
                var predicted = observedStart + observedVelocity * t + Physics.gravity * observedGravity * (t * t * .5f);
                Status = "Observed own native flight vs gravity model: " + Vector3.Distance(predicted, observed.transform.position).ToString("F3") + "m error at " + t.ToString("F2") + "s; collisions and custom gravity can differ.";
            }
        }

        if (Mode == "Projectile Material Gallery")
            return;
        if (Mode == "Projectile Target Painter" && PickSurface(out var point, out _) && targets.Count < 24)
            targets.Add(Shape("Training Target", PrimitiveType.Sphere, point, Vector3.one * .25f).transform);
        if (Edge(A) && !flying)
            Launch();
        if (!flying)
        {
            if (ball != null)
                ball.position = CreativeTools.Right.position;
        }
        else
        {
            float dt = Mathf.Min(Time.deltaTime, .03f);
            elapsed += dt;
            velocity += Physics.gravity * dt;
            Vector3 a = ball!.position, b = a + velocity * dt;
            if (Physics.Linecast(a, b, out var hit, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
            {
                b = hit.point + hit.normal * .04f;
                velocity = Vector3.Reflect(velocity, hit.normal) * .75f;
                bounces++;
            }

            ball.position = b;
            if (history.Count < 600)
                history.Add(b);
            if (Mode == "Projectile Catch Challenge" && elapsed > .3f && (b - CreativeTools.Left.position).sqrMagnitude < .04f)
            {
                score++;
                flying = false;
                Status = "Caught | Score " + score;
            }

            if (Mode is "Projectile Ring Gate Course" or "Projectile Ricochet Course" or "Projectile Intercept Trainer" or "Projectile Target Painter")
            {
                if (gate < targets.Count && DistanceSegment(targets[gate].position, a, b) < .22f && (Mode != "Projectile Ricochet Course" || bounces >= required))
                {
                    gate++;
                    score++;
                    Status = "Hit " + gate + " / " + targets.Count + " | Score " + score;
                }
            }

            if (Mode == "Projectile Intercept Trainer")
                for (int i = 0; i < targets.Count; i++)
                    targets[i].position = start + Forward * (3 + i) + CreativeTools.Head.right * Mathf.Sin(Time.time * (1 + i * .2f));
            if (Mode == "Projectile Range Calibrator" && observed == null)
            {
                Vector3 predicted = start + launchVelocity * elapsed + Physics.gravity * (elapsed * elapsed * .5f);
                Status = "Simulated path error " + Vector3.Distance(predicted, b).ToString("F3") + "m | Bounces " + bounces;
            }

            if (elapsed > 8 || velocity.sqrMagnitude < .01f)
            {
                flying = false;
                replay.Clear();
                replay.AddRange(history);
            }
        }

        if (playReplay && replay.Count > 1)
        {
            int count = Mathf.Clamp((int)((Time.time - launched) * 60), 2, replay.Count);
            trail!.positionCount = count;
            for (int i = 0; i < count; i++)
                trail.SetPosition(i, replay[i]);
            if (count == replay.Count)
                playReplay = false;
        }
    }

    private static float DistanceSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        var d = b - a;
        return Vector3.Distance(point, a + d * Mathf.Clamp01(Vector3.Dot(point - a, d) / Mathf.Max(.00001f, d.sqrMagnitude)));
    }

    private void Launch()
    {
        if (ball == null)
            return;
        start = ball.position = CreativeTools.Right.position;
        launchVelocity = velocity = CreativeTools.Right.forward * (3 + Amount * 9);
        elapsed = 0;
        bounces = gate = 0;
        flying = true;
        history.Clear();
    }

    protected override void Panel()
    {
        Amount = Slider("Training speed", Amount, 0, 1);
        if (Button("Launch local training ball"))
            Launch();
        if (Mode != "Projectile Material Gallery" && Button("Place next target at aim") && targets.Count < 24)
        {
            var p = GunLib.HasHit ? GunLib.LastHit.point : CreativeTools.Right.position + CreativeTools.Right.forward * 3;
            targets.Add(Shape("Training Target", PrimitiveType.Sphere, p, Vector3.one * .25f).transform);
        }

        if (Mode == "Projectile Ricochet Course")
            required = Mathf.RoundToInt(Slider("Required bounces", required, 1, 5));
        if (Mode == "Projectile Replay Trails" && Button("Replay last trajectory"))
        {
            replay.Clear();
            replay.AddRange(history);
            playReplay = true;
            launched = Time.time;
        }

        if (Button("Clear targets"))
        {
            foreach (var t in targets)
            {
                Objects.Remove(t.gameObject);
                Destroy(t.gameObject);
            }

            targets.Clear();
            gate = 0;
        }

        Text(ProjectileCatalog.Selected?.Name ?? "No native throwable catalog");
        if (Button("Next native material"))
            ProjectileCatalog.Next();
        if (Mode == "Projectile Material Gallery" && Button("Inspect selected loaded native mesh"))
        {
            var native = ProjectileCatalog.Resolve(ProjectileCatalog.Selected, false);
            if (native == null)
            {
                Status = ProjectileCatalog.Status;
                return;
            }

            if (preview != null)
            {
                Objects.Remove(preview.gameObject);
                Destroy(preview.gameObject);
            }

            var mesh = native.projectilePrefab.GetComponentInChildren<MeshFilter>();
            var renderer = native.projectilePrefab.GetComponentInChildren<MeshRenderer>();
            if (mesh != null && renderer != null)
            {
                var obj = new GameObject("ChudOS Projectile Mesh Preview");
                Objects.Add(obj);
                obj.transform.position = CreativeTools.Position + Forward;
                obj.transform.localScale = mesh.transform.lossyScale;
                obj.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                obj.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                preview = obj.transform;
                Status = "Local mesh inspection; native components were not cloned";
            }
        }

        if (Button("Request normal native release"))
        {
            ProjectileCatalog.Release(ProjectileCatalog.Selected, false);
            Status = ProjectileCatalog.Status;
        }

        if (Mode == "Projectile Range Calibrator" && Button("Observe my nearest active native projectile"))
        {
            observed = null;
            float best = 900;
            foreach (var item in UnityEngine.Object.FindObjectsByType<SlingshotProjectile>(FindObjectsSortMode.None))
            {
                if (item == null || item.projectileOwner == null || NetworkSystem.Instance == null || NetworkSystem.Instance.LocalPlayer == null || item.projectileOwner.ActorNumber != NetworkSystem.Instance.LocalPlayer.ActorNumber || item.GetComponent<Rigidbody>() == null || !item.gameObject.activeInHierarchy)
                    continue;
                float d = (item.transform.position - CreativeTools.Position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    observed = item;
                }
            }

            if (observed != null)
            {
                observedStart = observed.transform.position;
                observedVelocity = observed.GetComponent<Rigidbody>().linearVelocity;
                observedToken = observed.myProjectileCount;
                observedTime = Time.time;
                observedGravity = observed.gravityMultiplier;
                Status = "Observing an owned native projectile";
            }
            else
                Status = "No owned active projectile within 30m";
        }

        Text("A / Space launches. Local target hits do not represent native network hits.");
    }

    protected override void Cleanup()
    {
        ProjectileCatalog.CancelPending();
        base.Cleanup();
    }
}
