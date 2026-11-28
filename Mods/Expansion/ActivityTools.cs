#nullable disable
/*
 * Eclipse Menu  Mods/Custom.cs
 * A brand-new mod menu for Gorilla Tag with over 1000+ mods
 *
 * Copyright (C) 2026  HZMGTX
 * https://github.com/HZMGTX/Eclipse-Menu
 *
 * Remade from Nova Menu (https://github.com/HZMGTX/Nova)
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;
namespace ChudOS.Mods.Expansion;
internal static class Beta4ActivityTools
{
        internal static Transform Head => GorillaTagger.Instance.headCollider.transform;
        internal static float Scale => GTPlayer.Instance.scale;

        /// <summary>Where you are looking, flattened onto the ground.</summary>
        internal static Vector3 LookFlat()
        {
            Vector3 look = Head.forward;
            look.y = 0f;
            return look.sqrMagnitude < 0.0001f ? Vector3.forward : look.normalized;
        }

        // â”€â”€ Colour â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        public static readonly string[] ColorNames = { "Mine", "Rainbow", "Gold", "Ice", "Fire", "Galaxy" };
        private static int colorMode;

        public static void SetColorMode(int mode) =>
            colorMode = Mathf.Clamp(mode, 0, ColorNames.Length - 1);

        /// <summary>The colour every Custom mod draws in, chosen with Custom Mods Colour.</summary>
        internal static Color MyColor
        {
            get
            {
                float t = Time.time;
                switch (colorMode)
                {
                    case 1: return Color.HSVToRGB(t * 0.15f % 1f, 0.85f, 1f);
                    case 2: return Color.Lerp(new Color(1f, 0.75f, 0.1f), new Color(1f, 0.95f, 0.5f), Mathf.PingPong(t * 0.5f, 1f));
                    case 3: return Color.Lerp(new Color(0.55f, 0.85f, 1f), Color.white, Mathf.PingPong(t * 0.4f, 1f));
                    case 4: return Color.Lerp(new Color(1f, 0.25f, 0f), new Color(1f, 0.8f, 0.1f), Mathf.PingPong(t * 1.5f, 1f));
                    case 5: return Color.Lerp(new Color(0.45f, 0.1f, 0.9f), new Color(0.1f, 0.4f, 1f), Mathf.PingPong(t * 0.3f, 1f));
                    default: return VRRig.LocalRig.playerColor;
                }
            }
        }

        // â”€â”€ Materials and pieces â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        private static Material vertexColored;

        /// <summary>A material that takes its colour from what it draws, for particles and lines.</summary>
        internal static Material VertexColored
        {
            get
            {
                if (vertexColored == null)
                {
                    Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    vertexColored = shader != null ? new Material(shader) : Beta4ActivityExtras.Glow(Color.white);
                }

                return vertexColored;
            }
        }

        /// <summary>One visual thing these mods keep track of, with its renderer kept to hand.</summary>
        internal sealed class Piece
        {
            public GameObject Object;
            public Renderer Renderer;
            public Vector3 Velocity;
            public float Born;
            public float Life;
            public float Size;
            public float Seed;
            public Vector3 Anchor;

            public bool Alive => Object != null;
        }

        internal static Transform Owner;
        private static int livePieces;
        internal static Piece MakePiece(PrimitiveType type, Color color, Vector3 scale)
        {
            if (livePieces >= Beta4Preferences.ObjectBudget) throw new InvalidOperationException("The activity object budget is full. Disable another activity or raise the budget.");
            GameObject made = Beta4ActivityExtras.Primitive(type, color, scale); if (Owner != null) made.transform.SetParent(Owner, true); livePieces++;
            return new Piece { Object = made, Renderer = made.GetComponent<Renderer>(), Born = Time.time, Seed = Random.value * 100f };
        }

        /// <summary>Destroys a piece's object and the material it was given.</summary>
        internal static void Discard(Piece piece)
        {
            if (piece == null)
                return;

            if (piece.Object != null) livePieces = Math.Max(0, livePieces - 1);
            GameObject made = piece.Object;
            Beta4ActivityExtras.Clear(ref made);
            piece.Object = null;
        }

        internal static void ClearPieces(List<Piece> pieces)
        {
            foreach (Piece piece in pieces)
                Discard(piece);
            pieces.Clear();
        }

        // Each primitive owns the material Beta4ActivityExtras.Primitive gave it, so the shared material
        // is coloured directly; reading .material would make a copy and leak the original.
        internal static void SetColor(Piece piece, Color color) =>
            piece.Renderer.sharedMaterial.color = color;

        internal static void SetAlpha(Piece piece, Color color, float alpha) =>
            piece.Renderer.sharedMaterial.color = new Color(color.r, color.g, color.b, alpha);

        /// <summary>A live piece: the one given if it still exists, otherwise a new one.</summary>
        internal static Piece Ensure(ref Piece piece, PrimitiveType type, Color color)
        {
            if (piece == null || !piece.Alive)
                piece = MakePiece(type, color, Vector3.one);
            return piece;
        }

        /// <summary>True on the frame a button goes down.</summary>
        internal static bool Pressed(bool down, ref bool held)
        {
            bool pressed = down && !held;
            held = down;
            return pressed;
        }

        internal static LineRenderer MakeLine(string name, float width)
        {
            LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
            line.material = VertexColored;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = width;
            return line;
        }

        internal static void DestroyLine(ref LineRenderer line)
        {
            if (line != null)
                Object.Destroy(line.gameObject);
            line = null;
        }

        // â”€â”€ State reset â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>Forgets what the stateful mods remembered, run whenever one of them is turned on.</summary>
        /// <remarks>
        /// Without it a mod picked up where it left off: Ice Skates relaunched you at an old
        /// speed, the bounce mods bounced off a fall from before, and a button held while
        /// turning a mod on counted as a press.
        /// </remarks>
        // â”€â”€ Particles â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>A particle system that grows and shrinks with you through its transform.</summary>
        internal static ParticleSystem MakeParticles(string name, Transform parent, Action<ParticleSystem> configure)
        {
            GameObject holder = new GameObject(name);
            if (parent != null)
                holder.transform.SetParent(parent, false);
            else
                holder.transform.localScale = Vector3.one * Scale;

            ParticleSystem particles = holder.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            holder.GetComponent<ParticleSystemRenderer>().material = VertexColored;

            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            configure(particles);
            particles.Play();
            return particles;
        }

        internal static void DestroyParticles(ref ParticleSystem particles)
        {
            if (particles != null)
                Object.Destroy(particles.gameObject);
            particles = null;
        }

        /// <summary>Moves a free-standing particle system and keeps it at your size.</summary>
        internal static void Follow(ParticleSystem particles, Vector3 position)
        {
            particles.transform.position = position;
            particles.transform.localScale = Vector3.one * Scale;
        }

        private static ParticleSystem.MinMaxGradient? rainbow;

        private static ParticleSystem.MinMaxGradient Rainbow
        {
            get
            {
                if (rainbow == null)
                {
                    Gradient gradient = new Gradient();
                    gradient.SetKeys(
                        new[]
                        {
                            new GradientColorKey(Color.red, 0f), new GradientColorKey(Color.yellow, 0.2f), new GradientColorKey(Color.green, 0.4f),
                            new GradientColorKey(Color.cyan, 0.6f), new GradientColorKey(Color.blue, 0.8f), new GradientColorKey(Color.magenta, 1f)
                        },
                        new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

                    rainbow = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
                }

                return rainbow.Value;
            }
        }

        // Every burst in every Custom mod is drawn by these two systems, one for sparks that
        // float and one for sparks that fall, instead of a new particle system per pop.
        private static ParticleSystem floatingSparks, fallingSparks;

        private static ParticleSystem Sparks(bool falling)
        {
            ref ParticleSystem system = ref falling ? ref fallingSparks : ref floatingSparks;
            if (system == null)
            {
                system = MakeParticles(falling ? "Eclipse_FallingSparks" : "Eclipse_FloatingSparks", null, particles =>
                {
                    var main = particles.main;
                    main.loop = true;
                    main.gravityModifier = falling ? 0.5f : 0f;
                    main.maxParticles = 1500;
                    main.scalingMode = ParticleSystemScalingMode.Local;

                    var emission = particles.emission;
                    emission.enabled = false;
                });

                system.transform.localScale = Vector3.one;
                Object.DontDestroyOnLoad(system.gameObject);
            }

            return system;
        }

        /// <summary>A one-off spray of rainbow sparks.</summary>
        /// <param name="direction">Sprays in a cone this way; without one, in every direction.</param>
        internal static void Burst(Vector3 at, int count, float speed, bool falling, Vector3? direction = null)
        {
            ParticleSystem system = Sparks(falling);
            float scale = Scale;
            ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams { position = at };

            for (int i = 0; i < count; i++)
            {
                Vector3 heading = direction == null
                    ? Random.onUnitSphere
                    : Vector3.Slerp(direction.Value.normalized, Random.onUnitSphere, Random.Range(0f, 0.3f)).normalized;

                spark.velocity = heading * (Random.Range(0.4f, 1f) * speed * scale);
                spark.startSize = Random.Range(0.02f, 0.05f) * scale;
                spark.startLifetime = Random.Range(0.8f, 1.6f);
                spark.startColor = Color.HSVToRGB(Random.value, 0.85f, 1f);
                system.Emit(spark, 1);
            }
        }

        // â”€â”€ Wrist text â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        internal static TextMeshPro MakeWristText(string name, Color color)
        {
            TextMeshPro text = new GameObject(name).AddComponent<TextMeshPro>();
            text.fontSize = 4.8f;
            text.alignment = TextAlignmentOptions.Center;
            text.richText = true;
            text.color = color;
            return text;
        }

        internal static void DestroyText(ref TextMeshPro text)
        {
            if (text != null)
                Object.Destroy(text.gameObject);
            text = null;
        }

        /// <summary>Floats text above a wrist, turned to face you.</summary>
        /// <remarks>Each gadget has its own height so several can be on at once.</remarks>
        internal static void PlaceOnWrist(TextMeshPro text, float height, bool rightWrist = false)
        {
            Transform wrist = rightWrist ? GorillaTagger.Instance.rightHandTransform : GorillaTagger.Instance.leftHandTransform;

            if (text.font == null) text.font = TMP_Settings.defaultFontAsset;
            text.transform.localScale = Vector3.one * (0.08f * Scale);
            text.transform.position = wrist.position + Vector3.up * (height * Scale);
            text.transform.LookAt(Head.position);
            text.transform.Rotate(0f, 180f, 0f);
        }

    internal static void ReleaseSharedResources()
    {
        DestroyParticles(ref floatingSparks); DestroyParticles(ref fallingSparks);
        if (vertexColored != null) Object.Destroy(vertexColored);
        vertexColored = null; livePieces = 0;
    }
}
