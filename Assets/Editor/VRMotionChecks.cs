using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class VRMotionChecks
{
    [MenuItem("Tools/Validate VR Motion")]
    public static void Run()
    {
        CheckFrameRates();
        CheckFlightForces();
        CheckMarkerProjection();
        CheckMotor();
        CheckRayHooks();
        CheckInput();
        Debug.Log("PASS: flight, HUD projection, isolated ray hooks, independent controller input and reset.");
    }

    private static Vector3 Step(ref Vector3 velocity, Vector3 acceleration, float damping, float dt) =>
        VRFlightMotor.IntegrateVelocity(ref velocity, acceleration, damping, dt);

    private static void CheckFrameRates()
    {
        Vector3 initial = new Vector3(8f, 12f, -3f);
        Vector3 acceleration = new Vector3(2f, -9.81f, 0f);
        foreach (float drag in new[] { 0f, 0.12f, 1f, 6f })
        {
            Vector3 expectedVelocity = initial;
            Vector3 expectedPosition = Step(ref expectedVelocity, acceleration, drag, 2f);
            foreach (int fps in new[] { 30, 72, 90, 120 })
            {
                Vector3 velocity = initial;
                Vector3 position = Vector3.zero;
                for (int i = 0; i < fps * 2; i++)
                    position += Step(ref velocity, acceleration, drag, 1f / fps);
                Require(Vector3.Distance(velocity, expectedVelocity) < 0.002f, "Velocity depends on frame rate");
                Require(Vector3.Distance(position, expectedPosition) < 0.003f, "Displacement depends on frame rate");
            }
        }
        Vector3 stalledVelocity = initial;
        Step(ref stalledVelocity, Vector3.zero, 6f, 0.5f);
        Require(Vector3.Dot(stalledVelocity, initial) > 0f && stalledVelocity.magnitude < initial.magnitude,
            "Drag reverses velocity during a slow frame");
    }

    private static object StaticCall(string name, params object[] args) =>
        typeof(VRFlightMotor).GetMethod(name, System.Reflection.BindingFlags.Static | BindingFlags.Public).Invoke(null, args);

    private static void CheckFlightForces()
    {
        Vector3 velocity = Vector3.right * 20f;
        Vector3 hook = (Vector3)StaticCall("GetHookAcceleration", Vector3.forward * 50f, 25f, 1f);
        Vector3 jet = (Vector3)StaticCall("GetJetAcceleration", Vector3.down, 12f, 1f);
        Step(ref velocity, hook + jet + new Vector3(0f, -9.81f, 0f) * 0.35f, 0.12f, 0.5f);
        Require(velocity.x > 18f && velocity.z > 10f && velocity.y > 0f,
            "Hook and jet must add to sideways momentum and lift the player");
        Vector3 released = velocity;
        Step(ref released, Vector3.zero, 0.12f, 2f);
        Require(released.magnitude > velocity.magnitude * 0.75f, "Released momentum fades too quickly");

        // A close anchor still pulls forward instead of commanding a braking velocity.
        Vector3 closePull = (Vector3)StaticCall("GetHookAcceleration", Vector3.forward * 2f, 25f, 1f);
        Require(closePull.z > 0f, "Hook brakes before reaching the release radius");
        Require((bool)StaticCall("PassesAnchor", Vector3.zero, Vector3.forward * 10f, Vector3.forward * 5f, 1.5f),
            "High-speed fly-through skips automatic release");
        Require(!(bool)StaticCall("PassesAnchor", Vector3.zero, Vector3.forward * 10f, new Vector3(5f, 0f, 5f), 1.5f),
            "Swinging past a distant anchor releases too early");

        foreach (int fps in new[] { 30, 72, 90, 120 })
        {
            Vector3 boosted = Vector3.zero;
            for (int i = 0; i < fps; i++) Step(ref boosted, jet, 0f, 1f / fps);
            Require(Mathf.Abs(boosted.y - 12f) < 0.001f, "Jet thrust depends on frame rate");
        }
    }


    private static void CheckMarkerProjection()
    {
        Require(VRHookHUD.ProjectMarker(new Vector3(10f, 5f, 20f), 1.5f, out Vector3 point), "Forward target hidden");
        Require(Vector3.Distance(point, new Vector3(0.75f, 0.375f, 1.5f)) < 0.0001f, "HUD projection misaligned");
        Require(!VRHookHUD.ProjectMarker(Vector3.back, 1.5f, out _), "Behind-camera marker visible");
        Require(!VRHookHUD.ProjectMarker(Vector3.zero, 1.5f, out _), "Projection divides by zero");
    }

    private static void CheckMotor()
    {
        var right = new VRHandController(new VRHandBindings());
        var left = new VRHandController(new VRHandBindings());
        var motor = new VRFlightMotor();
        var settings = new VRFlightSettings { drag = 0f };
        for (int i = 0; i < 90; i++) motor.Step(right, left, settings, Vector3.zero,
            new Vector3(0f, -9.81f, 0f), false, false, 1f / 90f);
        Require(Mathf.Abs(motor.Velocity.y + 9.81f) < 0.001f, "Gravity applied more than once per frame");
        right.JetAmount = 1f;
        left.JetAmount = 0.5f;
        right.Reset();
        Require(left.JetAmount == 0.5f, "Right reset modifies left thrust");
        motor.Reset();
        Require(motor.Velocity == Vector3.zero, "Respawn leaves momentum");
    }

    private static void CheckRayHooks()
    {
        var scene = SceneManager.CreateScene("RayHook checks", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        try
        {
            PhysicsScene physics = scene.GetPhysicsScene();
            GameObject player = MakeBox(scene, "Player", Vector3.forward * 2f);
            GameObject target = MakeBox(scene, "Hook target", Vector3.forward * 10f);
            target.tag = "attObj";
            target.layer = 10;
            var rightHand = new VRHandController(new VRHandBindings { firePoint = player.transform });
            var right = rightHand.Hook;
            var left = new RayGrappleHook();
            Ray ray = new Ray(Vector3.zero, Vector3.forward);
            physics.Simulate(0.02f);
            Vector3? preview = rightHand.GetAimPoint(20f, 1 << 10, player.transform);
            Require(preview.HasValue, "No preview for a valid target");
            Require(!right.IsAttached, "Preview attaches a hook");
            Require(right.Fire(physics, ray, 20f, 1 << 10, player.transform), "Ray fails to ignore own collider");
            Require(Mathf.Abs(right.Point.z - 9.5f) < 0.01f, "Anchor not at ray surface hit");
            Require(Vector3.Distance(right.Point, preview.Value) < 0.01f, "Preview and attachment disagree");
            Require(!rightHand.GetAimPoint(20f, 1 << 10, player.transform).HasValue, "Preview overrides an attached marker");
            Require(left.Fire(physics, ray, 20f, 1 << 10, player.transform), "Second hand cannot attach");
            right.Release();
            Require(left.IsAttached, "Releasing one hook cancels the other");
            target.transform.position += Vector3.right * 2f;
            Require(Mathf.Abs(left.Point.x - 2f) < 0.01f, "Anchor does not follow moving target");
            target.transform.position -= Vector3.right * 2f;
            GameObject wall = MakeBox(scene, "Non-hookable wall", Vector3.forward * 5f);
            physics.Simulate(0.02f);
            Require(!rightHand.GetAimPoint(20f, 1 << 10, player.transform).HasValue, "Preview shows through a solid blocker");
            Require(!left.TryFindTarget(ray, 20f, 1 << 10, player.transform, out _), "Obstructed aim finds a target");
            Require(left.IsAttached, "Preview changes an existing attachment");
            Require(!right.Fire(physics, ray, 20f, 1 << 10, player.transform), "Ray passes through solid blocker");
            UnityEngine.Object.DestroyImmediate(wall);
            Require(!rightHand.GetAimPoint(5f, 1 << 10, player.transform).HasValue, "Preview shows an out-of-range target");
            Require(!right.Fire(physics, ray, 5f, 1 << 10, player.transform), "Out-of-range target accepted");
            Require(!right.Fire(physics, new Ray(Vector3.zero, Vector3.back), 20f, 1 << 10, player.transform), "Miss attaches hook");
            // Fill the initial hit buffer with ignored trigger volumes to exercise overflow handling.
            for (int i = 0; i < 40; i++)
            {
                var volume = MakeBox(scene, "Ignored trigger", Vector3.forward * (3f + i * 0.1f));
                volume.GetComponent<BoxCollider>().isTrigger = true;
            }
            physics.Simulate(0.02f);
            Require(right.Fire(physics, ray, 20f, 1 << 10, player.transform), "Dense trigger scene loses valid target");
            target.SetActive(false);
            Require(!right.IsAttached && !left.IsAttached, "Inactive target leaves an attachment");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static GameObject MakeBox(Scene scene, string name, Vector3 position)
    {
        var obj = new GameObject(name, typeof(BoxCollider));
        SceneManager.MoveGameObjectToScene(obj, scene);
        obj.transform.position = position;
        return obj;
    }

    private static void CheckInput()
    {
        var device = InputSystem.AddDevice<Gamepad>();
        var controller = new GameObject("Input check controller");
        var action = new InputAction("Test jet", InputActionType.Button, "<Gamepad>/rightTrigger");
        var right = new VRHandController(new VRHandBindings { controller = controller.transform,
            trigger = new InputActionProperty(action) });
        var left = new VRHandController(new VRHandBindings());
        try
        {
            right.Enable(); left.Enable();
            InputSystem.QueueStateEvent(device, new GamepadState { rightTrigger = 1f });
            InputSystem.Update();
            right.ReadInput(10f, 0, controller.transform);
            left.ReadInput(10f, 0, controller.transform);
            Require(right.JetRequested && !left.JetRequested, "Jet input leaks between hands");
            right.Reset();
            right.ReadInput(10f, 0, controller.transform);
            Require(!right.JetRequested, "Held trigger restarts jet immediately after reset");
            InputSystem.QueueStateEvent(device, new GamepadState()); InputSystem.Update();
            right.ReadInput(10f, 0, controller.transform);
            InputSystem.QueueStateEvent(device, new GamepadState { rightTrigger = 1f }); InputSystem.Update();
            right.ReadInput(10f, 0, controller.transform);
            Require(right.JetRequested, "Trigger cannot restart after release");
        }
        finally
        {
            right.Disable(); left.Disable(); action.Dispose();
            InputSystem.RemoveDevice(device);
            UnityEngine.Object.DestroyImmediate(controller);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
