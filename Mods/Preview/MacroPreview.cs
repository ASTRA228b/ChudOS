// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Mods.Movement;
using Newtonsoft.Json;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class MacroPreview : PreviewFeature
{
    private int frame, other, trigger;
    private float from, to = 1, factor = 1, yaw, tolerance = .03f, next;
    private string report = "";
    private readonly List<Vector3> gates = new();
    private readonly List<int> branches = new();
    private readonly List<Transform> ghosts = new();
    private bool armed, ownedPlayback, previousPlay;
    private int playbackRevision;
    private MacroManager.RecordingData? inspection;
    private int inspectAt, blockedSegments;
    protected override void Setup()
    {
        Open();
        for (int i = 0; i < 4; i++)
        {
            var ghost = Shape("Macro Channel", PrimitiveType.Sphere, CreativeTools.Position, Vector3.one * .06f).transform;
            ghost.gameObject.SetActive(false);
            ghosts.Add(ghost);
        }
    }

    protected override void Tick()
    {
        var data = MacroManager.Selected;
        if (data == null || data.Frames.Count < 2)
            return;
        frame = Mathf.Clamp(frame, 0, data.Frames.Count - 1);
        if (inspection != null)
        {
            int end = Math.Min(inspectAt + 64, inspection.Frames.Count);
            for (; inspectAt < end; inspectAt++)
            {
                var a = inspection.Frames[inspectAt - 1];
                var b = inspection.Frames[inspectAt];
                if (Sweep(a.Body, b.Body, .15f) || Sweep(a.LeftPosition, b.LeftPosition, .05f) || Sweep(a.RightPosition, b.RightPosition, .05f) || Sweep(a.HeadPosition, b.HeadPosition, .1f))
                    blockedSegments++;
            }

            report = "Geometry sweep " + inspectAt + " / " + inspection.Frames.Count + " | Obstructed segments " + blockedSegments;
            if (inspectAt >= inspection.Frames.Count)
            {
                report += " | Body, hands and available head; no player moved.";
                inspection = null;
            }
        }

        if (Mode == "Macro Step Debugger")
        {
            var f = data.Frames[frame];
            foreach (var ghost in ghosts)
                ghost.gameObject.SetActive(true);
            ghosts[1].gameObject.SetActive(f.HeadPosition.Length == 3);
            ghosts[0].position = V(f.Body);
            ghosts[1].position = V(f.HeadPosition);
            ghosts[2].position = V(f.LeftPosition);
            ghosts[3].position = V(f.RightPosition);
        }

        if (Mode == "Macro Route Gate Validator" && PickSurface(out var p, out _) && gates.Count < 32)
            gates.Add(p);
        if (armed && Mode == "Conditional Macro Triggers" && !MacroManager.IsPlaying && Time.time > next)
        {
            bool condition = trigger == 0 ? A : trigger == 1 ? CreativeTools.Ground(out _) : CreativeTools.Body.linearVelocity.magnitude > 4;
            if (condition)
            {
                armed = false;
                MacroManager.Play();
                ownedPlayback = MacroManager.IsPlaying;
                playbackRevision = MacroManager.PlaybackRevision;
                next = Time.time + 2;
            }
        }

        if (Mode == "Branching Macro Routes" && ownedPlayback && previousPlay && !MacroManager.IsPlaying)
        {
            ownedPlayback = false;
            Status = "Branch complete; choose the next branch explicitly.";
        }

        previousPlay = MacroManager.IsPlaying;
        if (Mode == "Macro Drift Compensation")
        {
            MacroManager.BoundedCorrection = armed && !Photon.Pun.PhotonNetwork.InRoom;
        }
    }

    private static MacroManager.RecordingData Copy(MacroManager.RecordingData data) => JsonConvert.DeserializeObject<MacroManager.RecordingData>(JsonConvert.SerializeObject(data))!;
    private void Save(MacroManager.RecordingData copy, string suffix)
    {
        if (MacroManager.IsPlaying || MacroManager.Recording)
        {
            Status = "Stop playback and recording before editing";
            return;
        }

        copy.Name += " " + suffix;
        if (!MacroManager.Valid(copy))
        {
            Status = "Edited copy rejected by macro validation";
            return;
        }

        Directory.CreateDirectory(MacroManager.Folder);
        MacroManager.WriteRecording(copy, Path.Combine(MacroManager.Folder, Guid.NewGuid().ToString("N") + ".json"), false);
        MacroManager.Reload();
        Status = "Saved a separate validated " + suffix + " copy";
    }

    protected override void Panel()
    {
        if (Button("Next selected macro"))
        {
            MacroManager.Select(1);
            frame = 0;
        }

        var data = MacroManager.Selected;
        if (data == null || data.Frames.Count < 2)
        {
            Text("Select a recording with at least two frames");
            return;
        }

        Text(data.Name);
        frame = Mathf.RoundToInt(Slider("Frame", frame, 0, data.Frames.Count - 1));
        if (Mode == "Macro Step Debugger")
        {
            var f = data.Frames[frame];
            Text("Time " + f.Time.ToString("F3") + " | Body " + V(f.Body));
            Text("Velocity " + V(f.Velocity) + " | Grip L/R " + f.LeftGrip + " / " + f.RightGrip);
            Text("Trigger L/R " + f.LeftTrigger + " / " + f.RightTrigger);
            if (Button("Next frame"))
                frame = Math.Min(frame + 1, data.Frames.Count - 1);
            return;
        }

        if (Mode == "Macro Dry Run" && Button("Analyze sampled body sweep"))
        {
            inspection = data;
            inspectAt = 1;
            blockedSegments = 0;
            report = "Analyzing at most 64 frame segments per update";
        }

        if (Mode == "Macro Segment Retiming")
        {
            from = Slider("Interval start", from, 0, data.Frames[^1].Time);
            to = Slider("Interval end", Mathf.Max(to, from + .01f), from + .01f, data.Frames[^1].Time + .01f);
            factor = Slider("Duration multiplier", factor, .25f, 3);
            if (Button("Save retimed copy"))
            {
                var copy = Copy(data);
                foreach (var f in copy.Frames)
                {
                    float covered = Mathf.Clamp(f.Time - from, 0, to - from);
                    f.Time += (factor - 1) * covered;
                }

                Save(copy, "Retimed");
            }
        }

        if (Mode == "Macro Path Simplifier")
        {
            tolerance = Slider("Position error bound (m)", tolerance, .001f, .1f);
            if (Button("Save simplified copy"))
            {
                var copy = Copy(data);
                copy.Frames = Simplified(copy.Frames, tolerance);
                Save(copy, "Simplified");
            }
        }

        if (Mode == "Macro Spatial Retargeter")
        {
            yaw = Slider("Yaw degrees", yaw, -180, 180);
            factor = Slider("Spatial scale", factor, .5f, 1.5f);
            if (Button("Save retargeted copy at current body"))
            {
                var copy = Copy(data);
                Vector3 anchor = V(copy.Frames[0].Body), destination = CreativeTools.Position;
                Quaternion q = Quaternion.Euler(0, yaw, 0);
                foreach (var f in copy.Frames)
                {
                    foreach (var p in new[]
                    {
                        f.Body,
                        f.LeftPosition,
                        f.RightPosition,
                        f.HeadPosition
                    }

                    )
                        if (p.Length == 3)
                            Set(p, destination + q * (V(p) - anchor) * factor);
                    if (f.Velocity.Length == 3)
                        Set(f.Velocity, q * V(f.Velocity) * factor);
                    foreach (var r in new[]
                    {
                        f.LeftRotation,
                        f.RightRotation,
                        f.HeadRotation,
                        f.RigRotation
                    }

                    )
                        if (r.Length == 4)
                        {
                            var result = q * new Quaternion(r[0], r[1], r[2], r[3]);
                            r[0] = result.x;
                            r[1] = result.y;
                            r[2] = result.z;
                            r[3] = result.w;
                        }
                }

                Save(copy, "Retargeted");
            }
        }

        if (Mode == "Macro Channel Mixer")
        {
            other = Mathf.RoundToInt(Slider("Donor recording", other, 0, Math.Max(0, MacroManager.Recordings.Count - 1)));
            trigger = Mathf.RoundToInt(Slider("Channel: 0 hands, 1 head, 2 body", trigger, 0, 2));
            if (Button("Save channel mix"))
            {
                var donor = MacroManager.Recordings[other];
                var copy = Copy(data);
                for (int i = 0; i < copy.Frames.Count; i++)
                {
                    var dst = copy.Frames[i];
                    var src = donor.Frames[Mathf.RoundToInt(i / (float)(copy.Frames.Count - 1) * (donor.Frames.Count - 1))];
                    if (trigger == 0)
                    {
                        dst.LeftPosition = (float[])src.LeftPosition.Clone();
                        dst.RightPosition = (float[])src.RightPosition.Clone();
                        dst.LeftRotation = (float[])src.LeftRotation.Clone();
                        dst.RightRotation = (float[])src.RightRotation.Clone();
                        dst.LeftGrip = src.LeftGrip;
                        dst.RightGrip = src.RightGrip;
                        dst.LeftTrigger = src.LeftTrigger;
                        dst.RightTrigger = src.RightTrigger;
                    }
                    else if (trigger == 1)
                    {
                        dst.HeadPosition = (float[])src.HeadPosition.Clone();
                        dst.HeadRotation = (float[])src.HeadRotation.Clone();
                    }
                    else
                    {
                        dst.Body = (float[])src.Body.Clone();
                        dst.Velocity = (float[])src.Velocity.Clone();
                    }
                }

                copy.HasRigPose &= donor.HasRigPose;
                Save(copy, "Channel Mix");
            }
        }

        if (Mode == "Conditional Macro Triggers")
        {
            trigger = Mathf.RoundToInt(Slider("0 A/Space, 1 grounded, 2 speed >4", trigger, 0, 2));
            if (Button(armed ? "Disarm" : "Arm once"))
                armed = !armed;
        }

        if (Mode == "Branching Macro Routes")
        {
            if (Button("Add selected branch") && branches.Count < 16)
                branches.Add(MacroManager.Recordings.IndexOf(data));
            foreach (int branch in branches.ToArray())
                if (branch < MacroManager.Recordings.Count && Button("Choose branch: " + MacroManager.Recordings[branch].Name))
                {
                    MacroManager.Select(branch - MacroManager.Recordings.IndexOf(MacroManager.Selected!));
                    MacroManager.Play();
                    ownedPlayback = MacroManager.IsPlaying;
                    playbackRevision = MacroManager.PlaybackRevision;
                }
        }

        if (Mode == "Macro Drift Compensation")
        {
            Text("Offline only; bounded correction within 0.5m, cancels at obstructions.");
            MacroManager.CorrectionSpeed = Slider("Correction speed", MacroManager.CorrectionSpeed, .2f, 10);
            if (Button(armed ? "Disarm correction" : "Arm correction"))
                armed = !armed;
        }

        if (Mode == "Macro Route Gate Validator")
        {
            Text("Gun places ordered gates (max 32)");
            if (Button("Add current body gate") && gates.Count < 32)
                gates.Add(CreativeTools.Position);
            if (Button("Validate ordered gates"))
            {
                int at = 0;
                foreach (var f in data.Frames)
                    if (at < gates.Count && Vector3.Distance(V(f.Body), gates[at]) < .4f)
                        at++;
                report = "Ordered gates reached " + at + " / " + gates.Count;
            }

            if (Button("Clear gates"))
                gates.Clear();
        }

        Text(report);
    }

    private static float Error(float[] a, float[] b, float[] c, float t) => a.Length == 3 && b.Length == 3 && c.Length == 3 ? Vector3.Distance(V(b), Vector3.Lerp(V(a), V(c), t)) : 0;
    private static bool Sweep(float[] a, float[] b, float radius)
    {
        if (a.Length != 3 || b.Length != 3)
            return false;
        var delta = V(b) - V(a);
        return delta.sqrMagnitude > .000001f && Physics.SphereCast(V(a), radius, delta.normalized, out _, delta.magnitude, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
    }

    private static List<MacroManager.Frame> Simplified(List<MacroManager.Frame> frames, float tolerance)
    {
        var keep = new bool[frames.Count];
        keep[0] = keep[^1] = true;
        for (int i = 1; i < frames.Count; i++)
        {
            var a = frames[i - 1];
            var b = frames[i];
            if (a.LeftGrip != b.LeftGrip || a.RightGrip != b.RightGrip || a.LeftTrigger != b.LeftTrigger || a.RightTrigger != b.RightTrigger)
            {
                keep[i] = true;
                keep[i - 1] = true;
            }
        }

        var stack = new Stack<(int start, int end)>();
        int start = 0;
        for (int i = 1; i < frames.Count; i++)
            if (keep[i])
            {
                stack.Push((start, i));
                start = i;
            }

        while (stack.Count > 0)
        {
            var interval = stack.Pop();
            if (interval.end - interval.start < 2)
                continue;
            var a = frames[interval.start];
            var c = frames[interval.end];
            float worst = 1;
            int split = -1;
            for (int i = interval.start + 1; i < interval.end; i++)
            {
                var b = frames[i];
                float t = (b.Time - a.Time) / Mathf.Max(.00001f, c.Time - a.Time);
                float error = Mathf.Max(Mathf.Max(Error(a.Body, b.Body, c.Body, t), Error(a.LeftPosition, b.LeftPosition, c.LeftPosition, t)), Mathf.Max(Error(a.RightPosition, b.RightPosition, c.RightPosition, t), Error(a.HeadPosition, b.HeadPosition, c.HeadPosition, t))) / tolerance;
                if (RotationDeviation(a.LeftRotation, b.LeftRotation, c.LeftRotation, t) > .1f || RotationDeviation(a.RightRotation, b.RightRotation, c.RightRotation, t) > .1f || RotationDeviation(a.HeadRotation, b.HeadRotation, c.HeadRotation, t) > .1f || RotationDeviation(a.RigRotation, b.RigRotation, c.RigRotation, t) > .1f)
                    error = Mathf.Max(error, 2);
                if (error > worst)
                {
                    worst = error;
                    split = i;
                }
            }

            if (split >= 0)
            {
                keep[split] = true;
                stack.Push((interval.start, split));
                stack.Push((split, interval.end));
            }
        }

        return frames.Where((_, i) => keep[i]).ToList();
    }

    private static float RotationDeviation(float[] a, float[] b, float[] c, float t)
    {
        if (a.Length != 4 || b.Length != 4 || c.Length != 4)
            return 0;
        return Quaternion.Angle(new Quaternion(b[0], b[1], b[2], b[3]), Quaternion.Slerp(new Quaternion(a[0], a[1], a[2], a[3]), new Quaternion(c[0], c[1], c[2], c[3]), t));
    }

    private static bool RotationChanged(float[] a, float[] b)
    {
        if (a.Length != 4 || b.Length != 4)
            return false;
        return Quaternion.Angle(new Quaternion(a[0], a[1], a[2], a[3]), new Quaternion(b[0], b[1], b[2], b[3])) > .1f;
    }

    private static void Set(float[] a, Vector3 p)
    {
        a[0] = p.x;
        a[1] = p.y;
        a[2] = p.z;
    }

    protected override void Cleanup()
    {
        if (ownedPlayback && playbackRevision == MacroManager.PlaybackRevision)
            MacroManager.Stop();
        if (Mode == "Macro Drift Compensation")
            MacroManager.BoundedCorrection = false;
        base.Cleanup();
    }
}
