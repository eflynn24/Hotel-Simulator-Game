using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class TemporaryMotelFrames
{
    public static void Run()
    {
        string phase = Environment.GetEnvironmentVariable("MOTEL_REVIEW_PHASE") ?? "Before";
        string folder = "Builds/Visual Reconstruction/" + phase + "/";
        var driver = new GameObject("Motel capture environment");
        var type = Type.GetType("DesertLantern.MotelWorld, Assembly-CSharp", true);
        var world = Activator.CreateInstance(type, driver.transform, false);
        var show = type.GetMethod("ShowClock");
        var camera = new GameObject("Motel capture camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.fieldOfView = 67;
        camera.nearClipPlane = .09f;
        camera.farClipPlane = 360f;
        var buffer = new RenderTexture(1440, 900, 24);
        camera.targetTexture = buffer;
        var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
        Capture("01-arrival", 965, new Vector3(-15.7f, 1.66f, -13.24f), new Vector3(-5.10f, 2.65f, 4.40f));
        Capture("02-forecourt", 720, new Vector3(.00f, 1.66f, -9.6f), new Vector3(.5f, 2.70f, 5.02f));
        Capture("03-reception", 1040, new Vector3(-9.60f, 1.66f, 4.62f), new Vector3(-9.60f, 1.44f, 8.62f));
        Capture("04-room-101", 1025, new Vector3(-3.98f, 1.66f, 6.82f), new Vector3(-4.77f, 1.35f, 10.43f));
        Capture("05-bathroom", 1025, new Vector3(-3.36f, 1.66f, 11.48f), new Vector3(-2.79f, 1.18f, 13.20f));
        Capture("06-blue-hour", 1180, new Vector3(-15.7f, 1.66f, -13.24f), new Vector3(-5.10f, 2.65f, 4.40f));
        Capture("07-night", 1300, new Vector3(-15.7f, 1.66f, -13.24f), new Vector3(-5.10f, 2.65f, 4.40f));
        CoreGameplayChecks.Run();
        var actorType = Type.GetType("DesertLantern.MotelWalker, Assembly-CSharp", true);
        string[] actors = { "Caretaker", "Guest-Mara", "Guest-Eli", "Guest-June", "Guest-Vic" };
        var cast = new System.Collections.Generic.List<object>();
        for (int id = 0; id < actors.Length; id++)
        {
            object actor = Activator.CreateInstance(actorType, driver.transform, actors[id],
                new Vector3(-6.1f + id * 1.05f, 0f, -1.92f + .09f * (id % 2)));
            cast.Add(actor);
            if (!(bool)actorType.GetProperty("CanSit").GetValue(actor))
                throw new InvalidOperationException("Missing seated clip for " + actors[id]);
            var field = actorType.GetField("graph", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var graph = (UnityEngine.Playables.PlayableGraph)field.GetValue(actor);
            graph.Evaluate(.43f + id * .35f);
            var body = (Transform)actorType.GetField("bodyModel", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).GetValue(actor);
            body.parent.rotation = Quaternion.Euler(0, 180f, 0);
            Debug.Log("CAST " + actors[id] + " " + string.Join(", ", Array.ConvertAll(
                body.GetComponentsInChildren<Renderer>(), renderer => string.Join("/", Array.ConvertAll(
                    renderer.sharedMaterials, material => material.name + (material.mainTexture == null ? "" : "+texture"))))));
        }
        Capture("08-character-wardrobe", 923, new Vector3(-3.76f, 1.41f, -5.38f), new Vector3(-4f, 1.13f, -1.92f));
        foreach (object actor in cast)
            DestroyActor(actor);

        object seatedActor = Activator.CreateInstance(actorType, driver.transform, "Caretaker",
            new Vector3(-10.95f, .008f, 5.86f));
        var seat = (Vector3)type.GetField("ReceptionSeat").GetValue(null);
        actorType.GetMethod("Sit").Invoke(seatedActor, new object[] { seat });
        Physics.SyncTransforms();
        for (int frame = 0; frame < 8; frame++)
            actorType.GetMethod("Move").Invoke(seatedActor, new object[] { Vector3.zero, .055f });
        var seatedGraph = (UnityEngine.Playables.PlayableGraph)actorType.GetField("graph",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(seatedActor);
        seatedGraph.Evaluate(.74f);
        Capture("09-lobby-seating", 923, new Vector3(-9.48f, 1.42f, 6.41f), new Vector3(-11.32f, .87f, 5.81f));
        actorType.GetMethod("Stand").Invoke(seatedActor, Array.Empty<object>());
        for (int frame = 0; frame < 8; frame++)
            actorType.GetMethod("Move").Invoke(seatedActor, new object[] { Vector3.zero, .055f });
        if ((float)actorType.GetProperty("SeatBlend").GetValue(seatedActor) != 0f)
            throw new InvalidOperationException("Seated animation failed to return to standing.");
        DestroyActor(seatedActor);

        void DestroyActor(object actor)
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var actorGraph = (UnityEngine.Playables.PlayableGraph)actorType.GetField("graph", flags).GetValue(actor);
            actorGraph.Destroy();
            var model = (Transform)actorType.GetField("bodyModel", flags).GetValue(actor);
            UnityEngine.Object.DestroyImmediate(model.parent.gameObject);
        }
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(driver);

        void Capture(string name, int minute, Vector3 at, Vector3 look)
        {
            show.Invoke(world, new object[] { minute, camera, 1 });
            camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look-at));
            type.GetMethod("PresentRoomInteriors")?.Invoke(world, new object[] { at, at });
            camera.Render();
            RenderTexture.active = buffer;
            pixels.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
            pixels.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(folder + name + ".jpg", pixels.EncodeToJPG(92));
            Debug.Log($"VISUAL_REVIEW {name} editorBatches={UnityStats.batches} editorTriangles={UnityStats.triangles}");
        }
    }
}
