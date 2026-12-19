// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed partial class TablePreview : PreviewFeature
{
    private Vector3 origin, goal;
    private Transform? ball;
    private Rigidbody? body;
    private LineRenderer? path;
    private readonly List<Transform> rods = new(), enemies = new(), turrets = new();
    private readonly List<float> health = new();
    private int score, shots, lives = 10, wave;
    private float spawn;
    private bool running;
    protected override void Setup()
    {
        Open();
        foreach (var button in ChudOS.Core.Managers.ButtonManager.Buttons.ToArray())
            if (button.Enabled && button.Name != Mode && (button.Run.Method.DeclaringType == typeof(GamePreview) || button.Run.Method.DeclaringType == typeof(TablePreview)))
                ChudOS.Core.Managers.ButtonManager.SetEnabled(button, false);
        origin = Floor(2);
        goal = origin + Forward * 3;
        if (Mode == "Frisbee Golf")
        {
            ball = Shape("Disc", PrimitiveType.Cylinder, origin + Vector3.up, new Vector3(.22f, .025f, .22f), true, true).transform;
            body = ball.GetComponent<Rigidbody>();
            var basket = Shape("Basket", PrimitiveType.Cylinder, goal + Vector3.up * .5f, new Vector3(.5f, .04f, .5f));
        }

        if (Mode == "Puck Curling")
        {
            Shape("Curling Table", PrimitiveType.Cube, origin, new Vector3(2, .1f, 5), true);
            ball = Shape("Curling Stone", PrimitiveType.Cylinder, origin - Vector3.forward * 2 + Vector3.up * .15f, new Vector3(.2f, .08f, .2f), true, true).transform;
            body = ball.GetComponent<Rigidbody>();
            goal = origin + Vector3.forward * 1.5f;
            path = Line("Curling House", 48, true);
            CreativeTools.Circle(path, goal + Vector3.up * .06f, Vector3.up, .5f);
        }

        if (Mode == "Foosball")
        {
            Shape("Foosball Field", PrimitiveType.Cube, origin, new Vector3(1.4f, .08f, 2), true);
            for (int s = -1; s <= 1; s += 2)
                Shape("Side Rail", PrimitiveType.Cube, origin + new Vector3(s * .72f, .12f, 0), new Vector3(.08f, .25f, 2), true);
            for (int i = 0; i < 4; i++)
            {
                var rod = Shape("Rod", PrimitiveType.Cylinder, origin + new Vector3(0, .25f, (i - 1.5f) * .4f), new Vector3(.02f, .75f, .02f), false).transform;
                rod.rotation = Quaternion.Euler(0, 0, 90);
                rods.Add(rod);
                for (int k = -1; k <= 1; k++)
                {
                    var player = Shape("Table Player", PrimitiveType.Cube, rod.position + new Vector3(k * .35f, -.08f, 0), new Vector3(.08f, .2f, .08f), true).transform;
                    player.SetParent(rod, true);
                }
            }

            ball = Shape("Foosball Ball", PrimitiveType.Sphere, origin + Vector3.up * .2f, Vector3.one * .06f, true, true).transform;
            body = ball.GetComponent<Rigidbody>();
        }

        Status = "Local physics game. R / B resets; controls below.";
    }

    protected override void Tick()
    {
        if (Edge(B))
        {
            ResetBall();
            score = shots = 0;
        }

        if (Mode == "Frisbee Golf" && body != null && ball != null)
        {
            if (LG)
            {
                body.isKinematic = true;
                ball.SetPositionAndRotation(CreativeTools.Left.position, CreativeTools.Left.rotation);
            }
            else if (body.isKinematic)
            {
                body.isKinematic = false;
                body.linearVelocity = CreativeTools.Left.forward * (3 + Amount * 7);
                shots++;
            }

            if ((ball.position - goal - Vector3.up * .5f).magnitude < .3f && body.linearVelocity.magnitude < 3)
            {
                score++;
                ResetBall();
            }

            Status = "Throws " + shots + " | Baskets " + score;
        }

        if (Mode == "Puck Curling" && ball != null && body != null)
        {
            if ((ball.position - origin).sqrMagnitude > 50)
                ResetBall();
            if (A)
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, Vector3.zero, Time.deltaTime * .1f);
            else
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, Vector3.zero, Time.deltaTime * .5f);
            Status = "Distance to button " + Vector3.ProjectOnPlane(ball.position - goal, Vector3.up).magnitude.ToString("F2") + "m | Hold A / Space to sweep";
        }

        if (Mode == "Foosball" && ball != null && body != null)
        {
            for (int i = 0; i < rods.Count; i++)
            {
                bool active = (i & 1) == 0 ? LG : RG;
                rods[i].rotation = Quaternion.Euler(0, 0, 90) * Quaternion.Euler(active ? Mathf.Sin(Time.time * 12) * 70 : 0, 0, 0);
            }

            if (Mathf.Abs(ball.position.z - origin.z) > 1.1f)
            {
                score += ball.position.z > origin.z ? 1 : -1;
                ResetBall();
            }

            Status = "Home minus away: " + score + " | Left / right grip spins team rods";
        }

        if (Mode == "Mini Tower Defense")
        {
            if (PickSurface(out var point, out _) && turrets.Count < 12)
                turrets.Add(Shape("Turret", PrimitiveType.Cylinder, point + Vector3.up * .2f, new Vector3(.2f, .4f, .2f)).transform);
            if (!running)
                return;
            if (Time.time > spawn && enemies.Count < 32)
            {
                spawn = Time.time + 2;
                wave++;
                enemies.Add(Shape("Wave Runner", PrimitiveType.Sphere, origin, Vector3.one * .18f).transform);
                health.Add(2 + wave / 5);
            }

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                e.position = Vector3.MoveTowards(e.position, goal, Time.deltaTime * .35f);
                if ((e.position - goal).sqrMagnitude < .04f)
                {
                    lives--;
                    RemoveEnemy(i);
                    continue;
                }

                foreach (var t in turrets)
                    if ((t.position - e.position).sqrMagnitude < 2)
                        health[i] -= Time.deltaTime;
                if (health[i] <= 0)
                {
                    score++;
                    RemoveEnemy(i);
                }
            }

            if (lives <= 0)
            {
                running = false;
                Status = "Defense ended. Score " + score;
            }
            else
                Status = "Lives " + lives + " | Wave " + wave + " | Score " + score;
        }
    }

    protected override void PhysicsTick()
    {
        if (Mode == "Frisbee Golf" && body != null && !body.isKinematic)
        {
            var v = body.linearVelocity;
            body.AddForce(Vector3.up * Mathf.Min(8, v.sqrMagnitude * .07f) - v * v.magnitude * .02f, ForceMode.Acceleration);
        }
    }

    private void RemoveEnemy(int index)
    {
        var obj = enemies[index].gameObject;
        Objects.Remove(obj);
        Destroy(obj);
        enemies.RemoveAt(index);
        health.RemoveAt(index);
    }

    private void ResetBall()
    {
        if (body != null)
        {
            body.isKinematic = false;
            body.position = Mode == "Puck Curling" ? origin - Vector3.forward * 2 + Vector3.up * .15f : origin + Vector3.up * .3f;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }
    }

    protected override void Panel()
    {
        Amount = Slider("Launch strength", Amount, 0, 1);
        if (Mode == "Mini Tower Defense")
        {
            Text("Gun places up to 12 turrets on the path from the start to the goal.");
            if (Button("Reset defense"))
            {
                running = false;
                while (enemies.Count > 0)
                    RemoveEnemy(enemies.Count - 1);
                lives = 10;
                wave = score = 0;
                spawn = Time.time;
            }

            if (Button(running ? "Pause" : "Start waves"))
                running = !running;
        }
        else if (Mode == "Puck Curling" && Button("Launch stone") && body != null)
        {
            ResetBall();
            body!.linearVelocity = Vector3.forward * (1 + Amount * 2);
            shots++;
        }

        if (Button("Reset ball"))
            ResetBall();
    }
}
