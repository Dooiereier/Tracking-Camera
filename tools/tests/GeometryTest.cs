using System;
using System.IO;
using TrackingCamera;
using UnityEngine;

/// <summary>Checks the place and zoom maths outside the game, and draws the icons to a picture. Run by tools/test.sh.</summary>
static class GeometryTest
{
    const double Rad = Math.PI / 180;
    static int failures;

    static void Check(string what, double got, double want, double tolerance)
    {
        var ok = Math.Abs(got - want) <= tolerance;
        if (!ok) { failures++; }
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}: {got:F4} (expected {want:F4})");
    }

    // The game's own latitude and longitude formula (PlanetNode.GetSurfacePosition).
    static Vector3d At(double lat, double lon) => new Vector3d(-Math.Cos(lat * Rad) * Math.Sin(lon * Rad), Math.Sin(lat * Rad), Math.Cos(lat * Rad) * Math.Cos(lon * Rad));

    // The craft's offset over time, for a craft whose way over the picture (in picture heights) is given.
    static Vector2[] Operate(Func<double, double> way, int fps, float strength, float seconds, double height = 0.01, int seed = 7)
    {
        var camera = new OperatedCamera(new System.Random(seed));
        var offsets = new Vector2[(int)(seconds * fps)];
        for (var i = 0; i < offsets.Length; i++)
        {
            var t = (double)i / fps;
            var direction = new Vector3d(0, way(t) * height, 1);
            camera.Follow(direction, new Vector3d(1, 0, 0), new Vector3d(0, 1, 0), (float)height, (float)(1000 * Math.Exp(0.02 * t)), 1f / fps, strength, true);
            offsets[i] = camera.Offset;
        }

        return offsets;
    }

    static float Largest(Vector2[] offsets, int from, int to)
    {
        var largest = 0f;
        for (var i = from; i < to; i++) { largest = Math.Max(largest, offsets[i].magnitude); }
        return largest;
    }

    // Holds an arrow for some seconds, then lets go for 3 s. Gives the m along the craft.
    static float Press(Composition focus, Vector2 arrow, float seconds, float pictureMetres)
    {
        var metres = 0f;
        focus.Held = arrow;
        for (var i = 0; i < (int)Math.Round(seconds * 60); i++) { metres += focus.Update(1f / 60, pictureMetres, 16f / 9).magnitude; }
        focus.Held = Vector2.zero;
        for (var i = 0; i < 180; i++) { metres += focus.Update(1f / 60, pictureMetres, 16f / 9).magnitude; }
        return metres;
    }

    static void Compose()
    {
        var focus = new Composition();
        Check("a short press adds nothing to its step", Press(focus, Vector2.up, 0.2f, 400) + focus.Offset.magnitude, 0, 0);
        Check("held 2 s: 8.75 m along the craft", Press(focus, Vector2.up, 1.99f, 400), 8.75, 0.15);
        Check("held 2 s: not moved in the picture", focus.Offset.magnitude, 0, 0);
        foreach (var picture in new[] { 3f, 400f, 9000f })
        {
            focus = new Composition();
            Press(focus, Vector2.up, 3f, picture);
            var three = focus.Offset.y;
            focus = new Composition();
            Press(focus, Vector2.up, 4f, picture);
            Console.WriteLine($"     picture {picture} m high: held 3 s {three:P1}, 4 s {focus.Offset.y:P1}");
            Press(focus, Vector2.up, 8f, picture);
            Press(focus, Vector2.right, 10f, picture);
            Check($"picture {picture} m high: ends in the lower left corner, y", focus.Offset.y, -0.45, 1e-4);
            Check($"picture {picture} m high: ends in the lower left corner, x", focus.Offset.x, -0.8, 1e-4);
        }

        var straight = Press(new Composition(), Vector2.up, 1.5f, 400);
        Check("diagonal: as fast as straight", Press(new Composition(), new Vector2(1, 1).normalized, 1.5f, 400), straight, 1e-3);
        focus = new Composition();
        Press(focus, new Vector2(1, 1).normalized, 12f, 400);
        Check("diagonal: ends in the lower left corner", (focus.Offset - new Vector2(-0.8f, -0.45f)).magnitude, 0, 1e-4);

        focus.Center();
        Press(focus, Vector2.zero, 1f, 400);
        Check("back to the middle", focus.Offset.magnitude, 0, 1e-4);
    }

    // Fast shake: what is left (in shares of the picture's height) after taking away the average over 0.5 s.
    static double Shake(Vector2[] offsets)
    {
        double sum = 0;
        for (var i = 15; i < offsets.Length - 15; i++)
        {
            var average = Vector2.zero;
            for (var k = -15; k <= 15; k++) { average += offsets[i + k]; }
            sum += (offsets[i] - (average / 31)).sqrMagnitude;
        }

        return Math.Sqrt(sum / (offsets.Length - 30));
    }

    static double Fastest(Vector2[] offsets, int fps)
    {
        double fastest = 0;
        for (var i = 1; i < offsets.Length; i++) { fastest = Math.Max(fastest, (offsets[i] - offsets[i - 1]).magnitude * fps); }
        return fastest;
    }

    static float ReachOf(params float[] nearAndFar)
    {
        var spans = new System.Collections.Generic.List<Vector2>();
        for (var i = 0; i < nearAndFar.Length; i += 2) { spans.Add(new Vector2(nearAndFar[i], nearAndFar[i + 1])); }
        return PlaceGeometry.Reach(spans);
    }

    static void Reach()
    {
        Check("size: Falcon 9 without its pad cameras", ReachOf(848, 849, 0, 12, 599, 600, 10, 40, 171, 173, 38, 61), 61, 0);
        Check("size: ring around an empty center", ReachOf(50, 55, 51, 56), 56, 0);
        Check("size: small craft, part on a 9 m boom", ReachOf(-1, 1, 10, 10.5f), 10.5, 0);
        Check("size: nothing measured", ReachOf(), 0, 0);
    }

    static void Operator()
    {
        var steady = Operate(t => 5 * t, 60, 1, 300);
        var flowing = new Vector2[steady.Length - 130];
        Array.Copy(steady, 130, flowing, 0, flowing.Length);
        Console.WriteLine($"     switched on: at most {Fastest(steady, 60):P2} per s, once");
        Check("switched on: at most 2% per s", Math.Max(Fastest(steady, 60), 0.02), 0.02, 1e-6);
        Console.WriteLine($"     steady craft: up to {Largest(steady, 0, steady.Length):P1} off, at most {Fastest(flowing, 60):P2} per s");
        Check("steady craft: drifts 2.5 to 4.5% off", Largest(steady, 0, steady.Length), 0.035, 0.01);
        Check("steady craft: at most 1.3% per s", Math.Max(Fastest(flowing, 60), 0.013), 0.013, 1e-6);
        Check("steady craft: drifting from the start", Largest(steady, 0, 120) > 0.005 ? 1 : 0, 1, 0);
        var turns = 0;
        for (var i = 2; i < steady.Length; i++) { turns += (steady[i].x - steady[i - 1].x) * (steady[i - 1].x - steady[i - 2].x) < 0 ? 1 : 0; }
        Console.WriteLine($"     steady craft: changes direction sideways every {300.0 / turns:F1} s");

        // The craft's place belongs to a moment up to 5 ms off the frame's own.
        foreach (var rate in new[] { 1.0, 5, 15 })
        {
            var random = new System.Random(5);
            var uneven = Operate(t => rate * (t + ((random.NextDouble() - 0.5) * 0.01)), 60, 1, 60);
            Check($"uneven frames, crossing {rate} pictures per s: fast shake under 0.05%", Shake(uneven), 0, 0.0005);
        }

        var stepped = Operate(t => 5 * Math.Floor(t * 50) / 50, 60, 1, 60);
        Check("moved 50 times a second, drawn at 60: fast shake under 0.05%", Shake(stepped), 0, 0.0005);

        // Liftoff: at rest, then 0.15 picture heights per s2 for 8 s, then steady.
        // The drift differs per camera and is 0 on average, so the average of many is what the liftoff does.
        const int cameras = 600;
        var behind = new Vector2[25 * 60];
        for (var seed = 0; seed < cameras; seed++)
        {
            var liftoff = Operate(t => t < 3 ? 0 : t < 11 ? 0.075 * (t - 3) * (t - 3) : 4.8 + (1.2 * (t - 11)), 60, 1, 25, 0.01, seed);
            for (var i = 0; i < behind.Length; i++) { behind[i] += liftoff[i] / cameras; }
        }

        Console.WriteLine($"     liftoff: {Largest(behind, 0, behind.Length):P1} behind, at most {Fastest(behind, 60):P1} per s");
        Check("liftoff: falls 2 to 6% behind", Largest(behind, 0, behind.Length), 0.04, 0.02);
        Check("liftoff: caught up 5 s after the end of it", Largest(behind, 16 * 60, 17 * 60), 0, 0.005);

        // A position change with a stutter: the first frames last long, but the game moves the craft for only part of that.
        foreach (var rate in new[] { 2.0, 5 })
        {
            var start = new Vector2[8 * 60];
            for (var seed = 0; seed < cameras; seed++)
            {
                var camera1 = new OperatedCamera(new System.Random(seed));
                double way = 0;
                for (var i = 0; i < start.Length; i++)
                {
                    var frame = i == 1 ? 0.2f : i == 2 ? 0.09f : 1f / 60;
                    way += rate * Math.Min(frame, 0.05);
                    camera1.Follow(new Vector3d(0, way * 0.01, 1), new Vector3d(1, 0, 0), new Vector3d(0, 1, 0), 0.01f, 1000, frame, 1, true);
                    start[i] += camera1.Offset / cameras;
                }
            }

            Console.WriteLine($"     stutter at a position change, crossing {rate} pictures per s: shifts {Largest(start, 0, start.Length):P2}");
            Check("... under 0.6%", Math.Max(Largest(start, 0, start.Length), 0.006), 0.006, 1e-6);
        }

        // Wide and narrow views in degrees, with the camera turning at 0, 2 and 6 degrees per s.
        var most = new float[3, 3];
        var views = new[] { 51.0, 5, 0.5 };
        var turns3 = new[] { 0.0, 2, 6 };
        for (var v = 0; v < 3; v++)
        for (var r = 0; r < 3; r++)
        {
            var height = 2 * Math.Tan(views[v] * Math.PI / 360);
            var moving = Operate(t => turns3[r] * Math.PI / 180 / height * t, 60, 1, 200, height);
            most[v, r] = Largest(moving, 0, moving.Length);
            Console.WriteLine($"     view {views[v]} deg, turning {turns3[r]} deg per s: up to {most[v, r]:P2} off, at most {Fastest(moving, 60):P2} per s");
            Check("... more than in a wider view and when turning slower", (v == 0 || most[v, r] > most[v - 1, r]) && (r == 0 || most[v, r] > most[v, r - 1]) ? 1 : 0, 1, 0);
        }

        Check("widest view: hardly any drift", Math.Max(most[0, 2], 0.005), 0.005, 1e-6);

        // Fit Craft: from a narrow view to the widest at once, and back.
        var jump = new OperatedCamera(new System.Random(7));
        var jumps = new Vector2[3600];
        for (var i = 0; i < jumps.Length; i++)
        {
            jump.Follow(new Vector3d(0, 0.03 * i / 60, 1), new Vector3d(1, 0, 0), new Vector3d(0, 1, 0), i / 600 % 2 == 0 ? 0.01f : 0.95f, 1000, 1f / 60, 1, true);
            jumps[i] = jump.Offset;
        }

        Check("jumping zoom: at most 2.5% per s", Math.Max(Fastest(jumps, 60), 0.025), 0.025, 1e-6);

        var slowest = Operate(t => 5 * t, 10, 1, 60);
        Check("10 pictures per s: still drifts", Largest(slowest, 0, slowest.Length) > 0.005 ? 1 : 0, 1, 0);
        var wild = Operate(t => 3 * Math.Sin(3 * t), 60, 2, 20);
        Check("wild craft at 200%: never past 20%", Math.Max(Largest(wild, 0, wild.Length), 0.2), 0.2, 1e-5);

        var slow = Operate(t => 0.3 * t + 0.2 * Math.Sin(t), 30, 1, 20);
        var fast = Operate(t => 0.3 * t + 0.2 * Math.Sin(t), 120, 1, 20);
        var apart = 0f;
        for (var i = 1; i < slow.Length; i++) { apart = Math.Max(apart, (slow[i] - fast[i * 4]).magnitude); }
        Check("30 and 120 fps differ by less than 1%", apart, 0, 0.01);
        Check("strength 0 is exact", Largest(Operate(t => 0.5 * t * t, 60, 0, 5), 0, 300), 0, 0);

        var camera = new OperatedCamera(new System.Random(7));
        Vector3d x = new Vector3d(1, 0, 0), y = new Vector3d(0, 1, 0);
        for (var i = 0; i < 600; i++) { camera.Follow(new Vector3d(0, 1e-6 * i * i, 1), x, y, 0.01f, 1000 + (10 * i), 1f / 60, 1, true); }
        var before = camera.Offset;
        camera.Hold(new Vector3d(0, 5, 1), 9000);
        Check("paused: stays the same", (camera.Offset - before).magnitude, 0, 0);
        for (var i = 0; i < 121; i++) { camera.Follow(new Vector3d(0, i, 1), x, y, 0.01f, 9000 + (500 * i), 1f / 60, 1, false); }
        Check("off: exact after 2 s", camera.Offset.magnitude + Math.Abs(camera.ZoomDistance - 1), 0, 0);
    }

    static int Main(string[] args)
    {
        var wrong = 0;
        foreach (var radius in new[] { 1274000.0, 6371000.0 })
        foreach (var lat in new[] { 0.0, 28.5, -60 })
        foreach (var lon in new[] { 0.0, 100, 279 })
        {
            var up = At(lat, lon);
            var east = (At(lat, lon + 0.001) - At(lat, lon - 0.001)).normalized;
            var north = (At(lat + 0.001, lon) - At(lat - 0.001, lon)).normalized;
            Check($"lat {lat} lon {lon}: heading 90 is east", Vector3d.Dot(PlaceGeometry.Heading(up, 90), east), 1, 1e-6);
            Check($"lat {lat} lon {lon}: heading 0 is north", Vector3d.Dot(PlaceGeometry.Heading(up, 0), north), 1, 1e-6);
            Check($"lat {lat} lon {lon}: right of east is south", Vector3d.Dot(PlaceGeometry.Turn(up, east, 90), north), -1, 1e-6);
            foreach (var degrees in new[] { 0.0, 60, 90, 120, 180, -60, -90, -120 })
            foreach (var km in new[] { 10.0, 100, 500 })
            {
                var point = PlaceGeometry.Go(up, PlaceGeometry.Turn(up, east, degrees), km * 1000, radius);
                var arc = Math.Atan2(Vector3d.Cross(up, point).magnitude, Vector3d.Dot(up, point)) * radius;
                var way = PlaceGeometry.Level(point - up, up).normalized;

                // Compass bearing from the craft to the camera, against forward (90) plus the turn.
                var bearing = Math.Atan2(Vector3d.Dot(way, east), Vector3d.Dot(way, north)) / Rad;
                if (Math.Abs(arc - km * 1000) > 0.01 || Math.Cos((bearing - 90 - degrees) * Rad) < 1 - 1e-9)
                {
                    wrong++;
                    Console.WriteLine($"FAIL lat {lat} lon {lon} turn {degrees} km {km}: bearing {bearing}, arc {arc}");
                }
            }
        }

        failures += wrong;
        Check("places in the wrong spot", wrong, 0, 0);
        Check("heading at the pole is a unit vector", PlaceGeometry.Heading(new Vector3d(0, 1, 0), 0).magnitude, 1, 1e-9);
        Check("lever let go holds", PlaceGeometry.Zoom(2, 0, 1, 1.5f), 2, 0);
        Check("lever up doubles in 1 s at 1x", PlaceGeometry.Zoom(2, 1, 1, 1), 4, 1e-5);
        Check("lever down halves in 1 s at 1x", PlaceGeometry.Zoom(2, -1, 1, 1), 1, 1e-5);
        Check("half lever is a quarter of the speed", PlaceGeometry.Zoom(2, 0.5f, 1, 1), 2 * Math.Pow(2, 0.25), 1e-4);
        var zoom = 1f;
        for (var i = 0; i < 100; i++) { zoom = PlaceGeometry.Zoom(zoom, 1, 0.01f, 1); }
        Check("same at any frame rate", zoom, 2, 1e-3);

        // A craft circling twice, 45 degrees up, where the picture is halfway: no jumps anywhere.
        float turn = 0, biggest = 0;
        for (var bearing = 1; bearing <= 720; bearing++)
        {
            var next = PlaceGeometry.KeepTurning(turn, Mathf.DeltaAngle(0, bearing), 0.5f);
            biggest = Math.Max(biggest, Math.Abs(next - turn));
            turn = next;
        }

        Check("biggest step of the picture's turn per degree", biggest, 1, 1e-3);
        Check("whole turns are dropped once upright", PlaceGeometry.KeepTurning(turn, 10, 0), 10, 0);

        Reach();
        Operator();
        Compose();
        const int size = 128;
        var pixels = new byte[size * 10 * size];
        for (var k = 0; k < 10; k++)
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            double px = (x + 0.5) / size * 2 - 1, py = 1 - (y + 0.5) / size * 2;
            var alpha = k == 0 ? IconArt.TrackingCamera(px, py) : k == 1 ? IconArt.Below(px, py) : IconArt.Arrow(px, py, (k - 2) * 45);
            pixels[y * size * 10 + k * size + x] = (byte)(255 * alpha);
        }

        using (var file = File.Create(args[0]))
        {
            var head = System.Text.Encoding.ASCII.GetBytes($"P5 {size * 10} {size} 255\n");
            file.Write(head, 0, head.Length);
            file.Write(pixels, 0, pixels.Length);
        }

        Console.WriteLine($"failures: {failures}");
        return failures;
    }
}
