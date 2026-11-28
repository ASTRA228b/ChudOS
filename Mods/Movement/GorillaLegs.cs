// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
// Inspired by the visual-only idea in PurpleMoonieee-Real/GorillaLegs.
// ChudOS uses a separate renderer skeleton; gameplay bones are never repositioned.

using ChudOS.Core.Managers;
using ChudOS.Libraries.Notifications;
using ChudOS.Stuff;
using UnityEngine;

namespace ChudOS.Mods.Movement;

[DefaultExecutionOrder(11000)]
internal sealed class GorillaLegs : MonoBehaviour
{
    private static GorillaLegs? instance;
    private static int style;
    private VRRig? rig;
    private Transform? visualRoot, leftShoulder, rightShoulder, leftHand, rightHand;
    private readonly Dictionary<Transform, Transform> bones = new();
    private readonly List<RendererState> renderers = new();
    private float nextLookup;

    [MenuButton("Gorilla Legs", ButtonType.Toggle, Category = "Movement", Order = 821, runOption = RunOption.Once, Description = "Local leg-like arms in your view and mirrors; visual only, with original gameplay hand positions")]
    public static void EnableLegs()
    {
        if (instance == null)
        {
            var main = UnityEngine.Object.FindFirstObjectByType<ChudOS.Core.Main>();
            if (main == null) throw new InvalidOperationException("ChudOS runtime is unavailable.");
            instance = main.GetComponent<GorillaLegs>() ?? main.gameObject.AddComponent<GorillaLegs>();
        }
        instance.enabled = true;
    }

    [MenuDisable("Gorilla Legs")]
    public static void DisableLegs()
    {
        if (instance != null) instance.enabled = false;
    }

    [MenuButton("Leg Style", ButtonType.Option, Category = "Settings", Order = 822, Options = new[] { "Natural", "Wide", "Compact" }, Description = "Choose the visual drop and stance for Gorilla Legs")]
    public static void SetStyle() => style = ButtonManager.GetButton("Leg Style")!.OptionIndex;

    private void LateUpdate()
    {
        try
        {
            if (rig != VRRig.LocalRig || (rig == null && renderers.Count > 0)) Clear();
            if (rig == null)
            {
                if (Time.unscaledTime < nextLookup) return;
                nextLookup = Time.unscaledTime + 1f;
                if (VRRig.LocalRig == null || !VRRig.LocalRig.gameObject.activeInHierarchy) return;
                Create(VRRig.LocalRig);
            }
            // Copy the game's finished animation once, then offset only the render bones.
            foreach (var pair in bones)
            {
                if (pair.Key == null || pair.Value == null) continue;
                pair.Value.localPosition = pair.Key.localPosition;
                pair.Value.localRotation = pair.Key.localRotation;
                pair.Value.localScale = pair.Key.localScale;
            }
            if (!rig!.enabled) return;
            float scale = rig.transform.lossyScale.y;
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f) return;
            float drop = style == 2 ? 0.22f : 0.33f;
            float stance = style == 1 ? 0.09f : 0f;
            Vector3 down = -rig.transform.up * (drop * scale);
            Vector3 back = -rig.transform.forward * (0.06f * scale);
            // Preserve the tracked hand pose before moving the shoulder ancestors.
            Vector3 left = leftHand!.position, right = rightHand!.position;
            leftShoulder!.position += down;
            rightShoulder!.position += down;
            leftHand.position = left + down + back - rig.transform.right * (stance * scale);
            rightHand.position = right + down + back + rig.transform.right * (stance * scale);
        }
        catch (Exception error)
        {
            Clear();
            ButtonManager.SetEnabled("Gorilla Legs", false);
            Debug.LogException(error);
            NotifyLib.MessageToast("Gorilla Legs stopped: the visual rig could not be updated.", 4000);
        }
    }

    private void Create(VRRig target)
    {
        rig = target;
        visualRoot = new GameObject("ChudOS.Legs.RenderSkeleton").transform;
        visualRoot.SetParent(target.transform, false);
        foreach (var renderer in target.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Transform[] original = renderer.bones;
            if (original == null || original.Length == 0) continue;
            Transform[] replacements = new Transform[original.Length];
            bool changed = false;
            for (int i = 0; i < original.Length; i++)
            {
                replacements[i] = CopyBone(original[i]);
                changed |= replacements[i] != original[i];
            }
            if (!changed) continue;
            renderers.Add(new RendererState(renderer, original));
            renderer.bones = replacements;
            renderer.rootBone = CopyBone(renderer.rootBone);
            Bounds bounds = renderer.localBounds;
            bounds.Expand(new Vector3(0.3f, 1.2f, 0.3f));
            renderer.localBounds = bounds;
        }
        leftShoulder = FindBone("shoulder.L");
        rightShoulder = FindBone("shoulder.R");
        leftHand = FindBone("hand.L");
        rightHand = FindBone("hand.R");
        if (renderers.Count == 0 || leftShoulder == null || rightShoulder == null || leftHand == null || rightHand == null)
            throw new InvalidOperationException("Gorilla Legs could not find the rendered shoulder and hand bones.");
    }

    private Transform CopyBone(Transform source)
    {
        if (source == null) return source!;
        if (source == rig!.transform) return visualRoot!;
        if (!source.IsChildOf(rig.transform)) return source;
        if (bones.TryGetValue(source, out Transform copy)) return copy;
        Transform parent = CopyBone(source.parent);
        copy = new GameObject("Legs." + source.name).transform;
        copy.SetParent(parent, false);
        copy.localPosition = source.localPosition;
        copy.localRotation = source.localRotation;
        copy.localScale = source.localScale;
        bones.Add(source, copy);
        return copy;
    }

    private Transform? FindBone(string name)
    {
        foreach (var pair in bones)
            if (pair.Key != null && pair.Key.name == name) return pair.Value;
        return null;
    }

    private void Clear()
    {
        foreach (var state in renderers) state.Restore();
        renderers.Clear();
        bones.Clear();
        if (visualRoot != null) Destroy(visualRoot.gameObject);
        visualRoot = leftShoulder = rightShoulder = leftHand = rightHand = null;
        rig = null;
    }

    private void OnDisable() => Clear();
    private void OnDestroy()
    {
        Clear();
        if (instance == this) instance = null;
    }

    private sealed class RendererState
    {
        private readonly SkinnedMeshRenderer renderer;
        private readonly Transform[] originalBones;
        private readonly Transform originalRoot;
        private readonly Bounds originalBounds;

        internal RendererState(SkinnedMeshRenderer target, Transform[] original)
        {
            renderer = target;
            originalBones = original;
            originalRoot = target.rootBone;
            originalBounds = target.localBounds;
        }

        internal void Restore()
        {
            if (renderer == null) return;
            renderer.bones = originalBones;
            renderer.rootBone = originalRoot;
            renderer.localBounds = originalBounds;
        }
    }
}
