// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Mods.Movement;
using ChudOS.Core.Managers;
using GorillaLocomotion.Swimming;
using UnityEngine;
using GorillaLocomotion.Gameplay;

namespace ChudOS.Mods.Preview;
internal sealed partial class ViewPreview : PreviewFeature
{
    private LineRenderer[] lines = Array.Empty<LineRenderer>();
    private readonly float[] spectrum = new float[128];
    private Vector3 lastHand, lastVelocity;
    private float next, scan;
    private WaterVolume[] water = Array.Empty<WaterVolume>();
    private Transform? anchor;
    private float ropeLength;
    private readonly Dictionary<TextMesh, Color> colors = new();
    private readonly List<TextMesh> contrastLabels = new();
    private readonly Vector3[] handHistory = new Vector3[24], vectorHistory = new Vector3[24], terrain = new Vector3[36];
    private readonly bool[] terrainValid = new bool[36];
    private readonly List<Vector3> crossings = new(4);
    private int historyCount, historyCursor;
    private float sampleTime, vignette;
    private GorillaRopeSwing[] ropes = Array.Empty<GorillaRopeSwing>();
    private GorillaRopeSwing? rope;
    private int ropeNode;
    private Vector3 lastNode;
    protected override void Setup()
    {
        Open();
        lines = Enumerable.Range(0, 24).Select(i => Line("Scan " + i, 2)).ToArray();
        lastHand = CreativeTools.Right.position;
        sampleTime = Time.unscaledTime;
    }

    protected override void Tick()
    {
        if (Mode == "Motion Comfort Vignette")
        {
            vignette = Mathf.MoveTowards(vignette, Mathf.Clamp01(CreativeTools.Body.linearVelocity.magnitude / 10) * Amount, Time.unscaledDeltaTime * (PreviewLimits.FlashGuard ? .3f : 2f));
            return;
        }

        if (Mode == "Accessibility Contrast Mode")
        {
            if (Time.unscaledTime < scan)
                return;
            scan = Time.unscaledTime + 2;
            foreach (var stale in colors.Keys.Where(t => t == null).ToArray())
                colors.Remove(stale);
            contrastLabels.RemoveAll(t => t == null);
            Objects.RemoveAll(o => o == null);
            foreach (var text in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                if (text != null && Owned(text.transform) && colors.Count < 64)
                {
                    if (!colors.ContainsKey(text))
                    {
                        colors[text] = text.color;
                        contrastLabels.Add(text);
                        var bounds = text.GetComponent<Renderer>().localBounds;
                        var backing = Shape("Contrast Backplate", PrimitiveType.Quad, text.transform.position, Vector3.one).transform;
                        backing.SetParent(text.transform, false);
                        backing.localPosition = bounds.center + Vector3.forward * .001f;
                        backing.localScale = new Vector3(Mathf.Max(.02f, bounds.size.x + .02f), Mathf.Max(.02f, bounds.size.y + .02f), 1);
                        var renderer = backing.GetComponent<Renderer>();
                        renderer.sortingOrder = text.GetComponent<Renderer>().sortingOrder - 1;
                        CreativeTools.Paint(renderer, Color.black);
                    }

                    text.color = Color.white;
                }

            return;
        }

        if (Time.unscaledTime < next)
            return;
        float dt = PreviewLimits.FlashGuard ? .4f : .1f;
        if (Mode == "Terrain Contour Scanner")
            dt = .4f;
        next = Time.unscaledTime + dt;
        dt = Mathf.Clamp(Time.unscaledTime - sampleTime, .01f, .5f);
        sampleTime = Time.unscaledTime;
        var p = CreativeTools.Right.position;
        Vector3 origin = CreativeTools.Head.position;
        if (Mode == "Terrain Contour Scanner")
        {
            Contours(origin);
            return;
        }

        if (Mode == "World Audio Spectrum")
        {
            AudioListener.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
        }

        if (Mode == "Waterline Visualizer" && Time.unscaledTime > scan)
        {
            scan = Time.unscaledTime + 2;
            water = UnityEngine.Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None);
        }

        if (Mode is "Rope Tension Overlay" or "Rope Path Prediction" && Time.unscaledTime > scan)
        {
            scan = Time.unscaledTime + 2;
            ropes = UnityEngine.Object.FindObjectsByType<GorillaRopeSwing>(FindObjectsSortMode.None).Take(64).ToArray();
        }

        if (Mode is "Rope Tension Overlay" or "Rope Path Prediction" && PickSurface(out var attach, out _))
        {
            if (anchor != null)
            {
                Objects.Remove(anchor.gameObject);
                Destroy(anchor.gameObject);
            }

            anchor = Shape("Rope Diagnostic Anchor", PrimitiveType.Sphere, attach, Vector3.one * .03f).transform;
            ropeLength = Vector3.Distance(attach, p);
            SelectRope(attach, 1f);
        }

        Vector3 velocity = (p - lastHand) / dt, accel = (velocity - lastVelocity) / dt;
        lastHand = p;
        lastVelocity = velocity;
        if (Mode == "Hand Motion Vector Field")
        {
            handHistory[historyCursor] = p;
            vectorHistory[historyCursor] = Vector3.ClampMagnitude(accel, 20);
            historyCursor = (historyCursor + 1) % 24;
            historyCount = Math.Min(24, historyCount + 1);
        }

        Vector3 trajectory = p, flight = CreativeTools.Right.forward * 8;
        if (rope != null && rope.nodes == null)
            rope = null;
        float measuredLength = rope != null ? RopeLength(rope) : 0;
        Camera? camera = Camera.main;
        Vector3 swingCenter = rope != null && rope.nodes is { Length: > 0 } && rope.nodes[0] != null ? rope.nodes[0].position : anchor != null ? anchor.position : p;
        Vector3 swingPoint = rope != null && ropeNode < rope.nodes.Length && rope.nodes[ropeNode] != null ? rope.nodes[ropeNode].position : p;
        Vector3 swingVelocity = rope != null ? (swingPoint - lastNode) / dt : CreativeTools.Body.linearVelocity;
        lastNode = swingPoint;
        Vector3 swingDelta = swingPoint - swingCenter, swingAxis = Vector3.Cross(swingDelta, swingVelocity);
        if (swingAxis.sqrMagnitude < .001f)
            swingAxis = CreativeTools.Head.right;
        float radius = Mathf.Max(.1f, swingDelta.magnitude), swingAngle = 0, swingOmega = Vector3.ProjectOnPlane(swingVelocity, swingDelta.normalized).magnitude / radius, initialAngle = Vector3.SignedAngle(Vector3.down, swingDelta, swingAxis) * Mathf.Deg2Rad;
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            line.enabled = i < Mathf.Max(4, Mathf.RoundToInt(lines.Length * PreviewLimits.EffectScale));
            if (!line.enabled)
                continue;
            Vector3 a = origin, b = origin;
            float angle = i * Mathf.PI * 2 / lines.Length;
            switch (Mode)
            {
                case "Echolocation":
                    Vector3 dir = Quaternion.Euler(Mathf.Sin(i * 2.4f + Time.time) * 70, i * 137.5f + Time.time * 40, 0) * Vector3.forward;
                    if (Physics.Raycast(origin, dir, out var echo, Mathf.Repeat(Time.time, 3) * 10, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    {
                        a = echo.point;
                        b = a + echo.normal * .06f;
                    }
                    else
                        line.enabled = false;
                    break;
                case "Collision Normal Field":
                    a = origin + new Vector3(Mathf.Cos(angle) * 2, 1, Mathf.Sin(angle) * 2);
                    if (Physics.Raycast(a, Vector3.down, out var h, 5, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    {
                        a = h.point;
                        b = a + h.normal * .25f;
                    }
                    else
                        line.enabled = false;
                    break;
                case "Terrain Contour Scanner":
                    a = origin + new Vector3(Mathf.Cos(angle) * 3, 2, Mathf.Sin(angle) * 3);
                    if (Physics.Raycast(a, Vector3.down, out var contour, 8, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    {
                        float level = Mathf.Round(contour.point.y * 2) * .5f;
                        a = new Vector3(contour.point.x, level, contour.point.z);
                        b = a + Vector3.right * .12f;
                    }
                    else
                        line.enabled = false;
                    break;
                case "Bounce Trajectory Planner":
                    a = trajectory;
                    flight += Physics.gravity * .08f;
                    b = a + flight * .08f;
                    if (Physics.Linecast(a, b, out var hit, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    {
                        b = hit.point + hit.normal * .01f;
                        flight = Vector3.Reflect(flight, hit.normal) * .65f;
                    }

                    trajectory = b;
                    break;
                case "Hand Motion Vector Field":
                    if (i >= historyCount)
                    {
                        line.enabled = false;
                        break;
                    }

                    int sample = (historyCursor - 1 - i + 24) % 24;
                    a = handHistory[sample];
                    b = a + vectorHistory[sample] * .025f;
                    break;
                case "World Audio Spectrum":
                    a = origin + Forward + CreativeTools.Head.right * (i - 12) * .025f;
                    b = a + Vector3.up * Mathf.Clamp(spectrum[i] * 10, 0, .6f);
                    break;
                case "Occlusion Frustum Viewer":
                    if (camera == null)
                    {
                        line.enabled = false;
                        break;
                    }

                    var ray = camera.ViewportPointToRay(new Vector3((i % 6) / 5f, (i / 6) / 3f, 0));
                    a = ray.origin;
                    b = Physics.Raycast(ray, out var occlusion, 10, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) ? occlusion.point : ray.GetPoint(10);
                    break;
                case "Waterline Visualizer":
                    bool found = false;
                    foreach (var volume in water)
                        if (volume != null && volume.GetSurfaceQueryForPoint(origin, out var s, false) && CreativeTools.Finite(s.surfacePoint))
                        {
                            a = s.surfacePoint + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                            b = a + new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)) * .12f;
                            Status = "Depth estimate " + (s.surfacePoint.y - origin.y).ToString("F2") + "m";
                            found = true;
                            break;
                        }

                    if (!found)
                        line.enabled = false;
                    break;
                case "Rope Tension Overlay":
                    if (rope != null && rope.nodes != null && rope.nodes.Length > 1)
                    {
                        if (i >= Math.Min(rope.nodes.Length - 1, 24) || rope.nodes[i] == null || rope.nodes[i + 1] == null)
                        {
                            line.enabled = false;
                            break;
                        }

                        a = rope.nodes[i].position;
                        b = rope.nodes[i + 1].position;
                        Status = "Sampled native rope length " + measuredLength.ToString("F2") + "m | Change from capture " + (measuredLength - ropeLength).ToString("F3") + "m (geometry estimate)";
                        break;
                    }

                    if (anchor == null || i > 0)
                    {
                        line.enabled = false;
                        break;
                    }

                    a = anchor.position;
                    b = p;
                    Status = "Extension " + Mathf.Max(0, Vector3.Distance(a, b) - ropeLength).ToString("F2") + "m | Diagnostic rope, not native force telemetry";
                    break;
                case "Rope Path Prediction":
                    if (anchor == null && rope == null)
                    {
                        line.enabled = false;
                        break;
                    }

                    a = swingCenter + Quaternion.AngleAxis(swingAngle * Mathf.Rad2Deg, swingAxis) * swingDelta;
                    swingOmega -= 9.81f / radius * Mathf.Sin(initialAngle + swingAngle) * .08f;
                    swingAngle += swingOmega * .08f;
                    b = swingCenter + Quaternion.AngleAxis(swingAngle * Mathf.Rad2Deg, swingAxis) * swingDelta;
                    Status = "Short rigid-rope swing estimate; not native solver telemetry";
                    break;
                default:
                    line.enabled = false;
                    break;
            }

            if (line.enabled)
            {
                line.SetPosition(0, a);
                line.SetPosition(1, b);
            }
        }
    }

    protected override void Panel()
    {
        Text("Local diagnostic view. Bounded to 24 lines at 10 Hz.");
        if (Mode is "Rope Tension Overlay" or "Rope Path Prediction")
        {
            Text("Gun selects a native rope near the hit, or a diagnostic anchor. Force is not measured.");
            if (Button("Select nearest native rope"))
                SelectRope(CreativeTools.Position, 5f);
        }

        Amount = Slider("Vignette / contrast", Amount, 0, 1);
    }

    private void OnGUI()
    {
        if (Mode != "Motion Comfort Vignette" || !CreativeTools.Ready)
            return;
        float intensity = vignette;
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, intensity);
        float w = Screen.width * .1f, h = Screen.height * .1f;
        GUI.DrawTexture(new Rect(0, 0, w, Screen.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(Screen.width - w, 0, w, Screen.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w, 0, Screen.width - w * 2, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w, Screen.height - h, Screen.width - w * 2, h), Texture2D.whiteTexture);
        GUI.color = old;
    }

    protected override void Cleanup()
    {
        foreach (var entry in colors)
            if (entry.Key != null)
                entry.Key.color = entry.Value;
        base.Cleanup();
    }

    private void LateUpdate()
    {
        if (Mode != "Accessibility Contrast Mode")
            return;
        foreach (var label in contrastLabels)
            if (label != null)
            {
                if (label.color != Color.white)
                    colors[label] = label.color;
                label.color = Color.white;
            }
    }

    private void Contours(Vector3 center)
    {
        foreach (var line in lines)
            line.enabled = false;
        float level = CreativeTools.Ground(out var ground, 2) ? Mathf.Round(ground.point.y * 2) * .5f : Mathf.Round((center.y - 1) * 2) * .5f;
        level += (Amount - .5f);
        for (int z = 0; z < 6; z++)
            for (int x = 0; x < 6; x++)
            {
                int i = z * 6 + x;
                var p = center + new Vector3((x - 2.5f) * .6f, 3, (z - 2.5f) * .6f);
                terrainValid[i] = Physics.Raycast(p, Vector3.down, out var hit, 10, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
                if (terrainValid[i])
                    terrain[i] = hit.point;
            }

        int used = 0, budget = Mathf.Clamp(Mathf.RoundToInt(24 * PreviewLimits.EffectScale), 4, 24);
        for (int z = 0; z < 5; z++)
            for (int x = 0; x < 5; x++)
            {
                int a = z * 6 + x, b = a + 1, c = a + 7, d = a + 6;
                if (!terrainValid[a] || !terrainValid[b] || !terrainValid[c] || !terrainValid[d])
                    continue;
                crossings.Clear();
                Crossing(terrain[a], terrain[b], level);
                Crossing(terrain[b], terrain[c], level);
                Crossing(terrain[c], terrain[d], level);
                Crossing(terrain[d], terrain[a], level);
                for (int i = 0; i + 1 < crossings.Count && used < budget; i += 2)
                {
                    var line = lines[used++];
                    line.enabled = true;
                    line.SetPosition(0, crossings[i] + Vector3.up * .01f);
                    line.SetPosition(1, crossings[i + 1] + Vector3.up * .01f);
                }
            }

        Status = "Measured contour " + level.ToString("F2") + "m | Segments " + used;
    }

    private void Crossing(Vector3 a, Vector3 b, float level)
    {
        if (Mathf.Abs(a.y - b.y) < .0001f)
            return;
        float t = (level - a.y) / (b.y - a.y);
        if (t >= 0 && t <= 1)
            crossings.Add(Vector3.Lerp(a, b, t));
    }

    private static float RopeLength(GorillaRopeSwing target)
    {
        float total = 0;
        for (int i = 1; i < Math.Min(target.nodes.Length, 128); i++)
            if (target.nodes[i] != null && target.nodes[i - 1] != null)
                total += Vector3.Distance(target.nodes[i].position, target.nodes[i - 1].position);
        return total;
    }

    private void SelectRope(Vector3 point, float maximum)
    {
        rope = null;
        float best = maximum * maximum;
        foreach (var candidate in ropes)
            if (candidate != null && candidate.isActiveAndEnabled && candidate.nodes != null)
                for (int i = 0; i < Math.Min(candidate.nodes.Length, 128); i++)
                    if (candidate.nodes[i] != null)
                    {
                        float distance = (candidate.nodes[i].position - point).sqrMagnitude;
                        if (distance < best)
                        {
                            rope = candidate;
                            ropeNode = i;
                            best = distance;
                        }
                    }

        if (rope != null)
        {
            ropeLength = RopeLength(rope);
            lastNode = rope.nodes[ropeNode].position;
            Status = "Selected native rope " + rope.ropeId;
        }
        else
            Status = "No native rope nearby; diagnostic anchor remains available";
    }
}
