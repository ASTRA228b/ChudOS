// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Core.Managers;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class PosePreview : PreviewFeature
{
    private VRRig? rig;
    private Vector3 savedPosition, savedScale, seat, previousVelocity;
    private Quaternion savedRotation;
    private Transform? leftLock, rightLock;
    private Vector3 leftOffset, rightOffset;
    private bool ownsRig;
    protected override void Setup()
    {
        Open();
        foreach (var button in ButtonManager.Buttons.ToArray())
            if (button.Category == "Rig" && button.Name != Mode && button.Type == ChudOS.Stuff.ButtonType.Toggle)
                ButtonManager.SetEnabled(button, false);
        rig = VRRig.LocalRig;
        if (rig == null || !rig.enabled)
        {
            Unavailable("requires your enabled local rig");
            return;
        }

        savedPosition = rig.transform.position;
        savedRotation = rig.transform.rotation;
        savedScale = rig.transform.localScale;
        seat = CreativeTools.Head.position;
        ownsRig = true;
        rig.enabled = false;
    }

    protected override void Tick()
    {
        if (rig == null || rig != VRRig.LocalRig)
        {
            Unavailable("local rig changed");
            return;
        }

        var body = CreativeTools.Position;
        var rotation = Quaternion.Euler(0, CreativeTools.Head.eulerAngles.y, 0);
        rig.transform.SetPositionAndRotation(body, rotation);
        rig.transform.localScale = savedScale;
        rig.leftHand.rigTarget.SetPositionAndRotation(CreativeTools.Left.position, CreativeTools.Left.rotation);
        rig.rightHand.rigTarget.SetPositionAndRotation(CreativeTools.Right.position, CreativeTools.Right.rotation);
        rig.head.rigTarget.SetPositionAndRotation(CreativeTools.Head.position, CreativeTools.Head.rotation);
        switch (Mode)
        {
            case "Seated Rig Calibration":
                rig.transform.position = body + Vector3.up * Mathf.Clamp(seat.y - CreativeTools.Head.position.y, -.5f, .5f);
                break;
            case "Slope-Aligned Rig":
                if (CreativeTools.Ground(out var hit, .8f))
                    rig.transform.rotation = Quaternion.RotateTowards(rotation, Quaternion.FromToRotation(Vector3.up, hit.normal) * rotation, 30f);
                break;
            case "Prop-Aware Hand Poses":
                string left = ChudOS.Mods.Holdables.SharedHoldables.VisualId(0), right = ChudOS.Mods.Holdables.SharedHoldables.VisualId(1);
                if (left.Length > 0)
                    rig.leftHand.rigTarget.rotation *= Grip(left, true);
                if (right.Length > 0)
                    rig.rightHand.rigTarget.rotation *= Grip(right, false);
                Status = "Context grip: " + left + " / " + right;
                break;
            case "Upper-Body Look Limiter":
                var angles = CreativeTools.Head.eulerAngles;
                rig.head.rigTarget.rotation = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, angles.x), -40, 40), angles.y, Mathf.Clamp(Mathf.DeltaAngle(0, angles.z), -20, 20));
                break;
            case "Center-of-Mass Rig Lean":
                var v = CreativeTools.Body.linearVelocity;
                var acceleration = Vector3.ClampMagnitude((v - previousVelocity) / Mathf.Max(.01f, Time.deltaTime), 10f);
                previousVelocity = v;
                rig.transform.rotation = Quaternion.Slerp(rotation, Quaternion.FromToRotation(Vector3.up, Vector3.up - acceleration * .035f) * rotation, Amount);
                break;
            case "Joint Limit Rig":
                var center = CreativeTools.Head.position - Vector3.up * .25f;
                rig.leftHand.rigTarget.position = center + Vector3.ClampMagnitude(CreativeTools.Left.position - center, .7f * CreativeTools.Scale);
                rig.rightHand.rigTarget.position = center + Vector3.ClampMagnitude(CreativeTools.Right.position - center, .7f * CreativeTools.Scale);
                break;
            case "Pose Contact Locks":
                if (Edge(A))
                {
                    leftLock = Anchor(CreativeTools.Left.position, out leftOffset);
                    rightLock = Anchor(CreativeTools.Right.position, out rightOffset);
                }

                if (leftLock != null)
                    rig.leftHand.rigTarget.position = leftLock.TransformPoint(leftOffset);
                if (rightLock != null)
                    rig.rightHand.rigTarget.position = rightLock.TransformPoint(rightOffset);
                break;
            case "Breathing Rig":
                rig.transform.localScale = Vector3.Scale(savedScale, new Vector3(1 + Mathf.Sin(Time.time * 1.5f) * .012f, 1 + Mathf.Sin(Time.time * 1.5f) * .007f, 1));
                break;
        }
    }

    private Transform? Anchor(Vector3 p, out Vector3 offset)
    {
        offset = Vector3.zero;
        if (!Physics.Raycast(p, Vector3.down, out var h, .3f, ~0, QueryTriggerInteraction.Ignore) || h.rigidbody == null || h.rigidbody.gameObject.name.StartsWith("ChudOS", StringComparison.Ordinal) == false)
            return null;
        offset = h.transform.InverseTransformPoint(p);
        return h.transform;
    }

    private static Quaternion Grip(string id, bool left)
    {
        float angle = id.Contains("Tablet") || id.Contains("Calculator") ? 55 : id.Contains("Wand") || id.Contains("Fork") ? 15 : 30;
        return Quaternion.Euler(0, 0, left ? angle : -angle);
    }

    protected override void Panel()
    {
        Text("Model-only pose. Tracked input stays unchanged.");
        Amount = Slider("Lean", Amount, 0, 1);
        if (Button("Recalibrate / release locks"))
        {
            seat = CreativeTools.Head.position;
            leftLock = rightLock = null;
        }
    }

    protected override void Cleanup()
    {
        if (ownsRig && rig != null)
        {
            rig.transform.localScale = savedScale;
            rig.transform.SetPositionAndRotation(savedPosition, savedRotation);
            if (CreativeTools.Ready)
            {
                rig.leftHand.rigTarget.SetPositionAndRotation(CreativeTools.Left.position, CreativeTools.Left.rotation);
                rig.rightHand.rigTarget.SetPositionAndRotation(CreativeTools.Right.position, CreativeTools.Right.rotation);
                rig.head.rigTarget.SetPositionAndRotation(CreativeTools.Head.position, CreativeTools.Head.rotation);
            }

            rig.enabled = true;
        }

        base.Cleanup();
    }
}
