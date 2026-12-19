// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using Photon.Pun;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class PeoplePreview : PreviewFeature
{
    private VRRig? target, other;
    private readonly Dictionary<AudioSource, bool> muted = new();
    private readonly List<PreviewDsp> filters = new();
    private float low, mid, high;
    private readonly Queue<float> speeds = new();
    private Transform? silhouette;
    private Vector3 previous;
    private float next, lastSpeed, jumpStart, lastTap;
    private bool airborne;
    private int highFives;
    protected override void Setup()
    {
        Open();
        silhouette = Shape("Scale Reference", PrimitiveType.Capsule, CreativeTools.Position, Vector3.one).transform;
        silhouette.gameObject.SetActive(false);
    }

    protected override void Tick()
    {
        if (Mode == "Mute Gun" && CreativeTools.Pressed(GunLib.UpdateRigGun(GunLib.AimHand, PointingAllowed && GunLib.AimPressed, GunLib.SelectPressed, ref target), ref primary))
        {
            ToggleMute();
        }

        if (Mode == "Consent-Based High-Five Tracker")
        {
            if (PhotonNetwork.LocalPlayer?.CustomProperties.TryGetValue("chudos.highfive.v1", out var own) != true || !Equals(own, true))
                return;
            foreach (var rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isLocal || !Consent(rig, "chudos.highfive.v1"))
                    continue;
                if (Time.time > lastTap && (rig.rightHandTransform.position - CreativeTools.Right.position).sqrMagnitude < .012f)
                {
                    highFives++;
                    lastTap = Time.time + 1;
                    Status = "Reciprocal proximity high-fives: " + highFives;
                }
            }

            return;
        }

        if (target == null || target.Creator == null)
            return;
        if (Mode == "Player Relative Scale Preview" && silhouette != null)
        {
            silhouette.gameObject.SetActive(true);
            silhouette.position = target.transform.position + Vector3.right * .5f;
            silhouette.localScale = new Vector3(.3f, .5f, .3f) * CreativeTools.Scale;
        }

        if (Time.time < next)
            return;
        next = Time.time + .1f;
        var p = target.transform.position;
        float speed = (p - previous).magnitude * 10;
        previous = p;
        if (Mode == "Player Motion Signature")
        {
            speeds.Enqueue(speed);
            while (speeds.Count > 60)
                speeds.Dequeue();
            Status = "Observed mean " + speeds.Average().ToString("F2") + " m/s | Acceleration " + ((speed - lastSpeed) * 10).ToString("F1") + " m/s² (estimate)";
            lastSpeed = speed;
        }

        if (Mode == "Player Jump Split Timer")
        {
            bool ground = Physics.Raycast(p, Vector3.down, .75f * target.scaleFactor, ChudOS.Mods.Movement.NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
            if (!ground && !airborne)
            {
                airborne = true;
                jumpStart = Time.time;
            }

            if (ground && airborne)
            {
                airborne = false;
                Status = "Observed airtime " + (Time.time - jumpStart).ToString("F2") + "s (estimate)";
            }
        }
    }

    private void ToggleMute()
    {
        if (target == null)
            return;
        foreach (var audio in target.GetComponentsInChildren<AudioSource>())
        {
            if (!muted.ContainsKey(audio))
                muted[audio] = audio.mute;
            audio.mute = !audio.mute;
        }
    }

    private void AttachFilters()
    {
        foreach (var filter in filters)
            if (filter != null)
            {
                filter.Configuration = new PreviewDsp.Settings();
                Destroy(filter);
            }

        filters.Clear();
        if (target == null)
            return;
        foreach (var audio in target.GetComponentsInChildren<AudioSource>())
        {
            var filter = audio.gameObject.AddComponent<PreviewDsp>();
            filter.Configuration = new PreviewDsp.Settings
            {
                Equalizer = true,
                Low = low,
                Mid = mid,
                High = high
            };
            filters.Add(filter);
        }
    }

    protected override void Panel()
    {
        if (Mode is "Player Camera Consent Beacon" or "Consent-Based High-Five Tracker")
        {
            string key = Mode == "Player Camera Consent Beacon" ? "chudos.cameraConsent.v1" : "chudos.highfive.v1";
            if (PhotonNetwork.InRoom && Button("Toggle my consent"))
            {
                var local = PhotonNetwork.LocalPlayer;
                bool consent = local.CustomProperties.TryGetValue(key, out var value) && Equals(value, true);
                local.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key, !consent } });
            }

            Text("Voluntary signal only; this cannot prevent recording.");
        }

        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal || rig.Creator == null)
                continue;
            if (Button((target == rig ? "> " : "") + rig.Creator.NickName))
            {
                other = target;
                target = rig;
                previous = rig.transform.position;
                speeds.Clear();
                airborne = false;
                if (Mode == "Per-Player Voice Equalizer")
                    AttachFilters();
            }

            if (Mode == "Player Camera Consent Beacon")
                Text(Consent(rig, "chudos.cameraConsent.v1") ? "Camera consent signaled" : "No camera consent signal");
        }

        if (Mode == "Mute Gun" && Button("Toggle selected mute"))
            ToggleMute();
        if (Mode == "Per-Player Voice Equalizer")
        {
            low = Slider("180 Hz dB", low, -12, 12);
            mid = Slider("1 kHz dB", mid, -12, 12);
            high = Slider("6.5 kHz dB", high, -12, 12);
            if (Button("Apply selected voice EQ"))
                AttachFilters();
            Text("Local voice output only. Existing filters are retained.");
        }

        if (Mode == "Cosmetic Comparison Board" && target != null && other != null)
        {
            Text("Visible renderer names; observed, not verified ownership");
            var a = target.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).Select(r => r.name).Distinct().Take(32).ToArray();
            var b = other.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).Select(r => r.name).Distinct().Take(32).ToArray();
            foreach (string name in a.Union(b))
                Text((a.Contains(name) ? "A" : "-") + " / " + (b.Contains(name) ? "B" : "-") + " " + name);
        }
    }

    protected override void Cleanup()
    {
        foreach (var m in muted)
            if (m.Key != null)
                m.Key.mute = m.Value;
        foreach (var f in filters)
            if (f != null)
                Destroy(f);
        if (PhotonNetwork.InRoom)
        {
            if (Mode == "Player Camera Consent Beacon")
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { "chudos.cameraConsent.v1", null } });
            if (Mode == "Consent-Based High-Five Tracker")
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { "chudos.highfive.v1", null } });
        }

        base.Cleanup();
    }
}
