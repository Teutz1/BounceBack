using UnityEngine;

namespace BounceRooms
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class BRPlayer : MonoBehaviour
    {
        public float walkingSpeed = 4.4f;
        public float gravity = 23f;
        public float mouseSensitivity = 1f;
        public Camera view;
        public Vector3 Velocity { get; private set; }
        public float Charge { get; private set; }
        public bool Bouncing { get; private set; }
        CharacterController body;
        BRGame game;
        float pitch, bounceCooldown, stepTime;
        bool wasCharging;
        int groundBounces;

        public void Init(BRGame owner)
        {
            game = owner;
            body = GetComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = Vector3.up * 0.9f;
            body.stepOffset = 0.25f;
            var cameraObject = new GameObject("First person camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = Vector3.up * 1.6f;
            view = cameraObject.AddComponent<Camera>();
            view.tag = "MainCamera";
            view.fieldOfView = 75;
            view.nearClipPlane = 0.08f;
            view.farClipPlane = 75;
            view.backgroundColor = new Color(0.07f, 0.07f, 0.035f);
            view.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.AddComponent<AudioListener>();
            var lamp = cameraObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 78;
            lamp.range = 19;
            lamp.intensity = 2.2f;
            lamp.color = new Color(1, 0.91f, 0.71f);
            lamp.shadows = LightShadows.None;
        }

        void Update()
        {
            if (game == null || !game.Playing) return;
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            Vector2 look = BRInput.Look() * mouseSensitivity;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -82, 82);
            view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            bounceCooldown -= dt;
            Vector2 input = BRInput.Move();
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            Vector3 v = Velocity;
            bool grounded = body.isGrounded;
            bool chargeHeld = BRInput.Key(KeyCode.Space);
            if (grounded && chargeHeld) Charge = Mathf.Min(1, Charge + dt / 0.7f);
            if (wasCharging && !chargeHeld && grounded && Charge > 0.04f)
            {
                if (direction.sqrMagnitude < 0.1f) direction = transform.forward;
                Vector3 launch = direction.normalized * Mathf.Lerp(6.5f, 12f, Charge);
                v.x = launch.x; v.z = launch.z;
                v.y = Mathf.Lerp(6.5f, 10f, Charge);
                Bouncing = true; groundBounces = 0; bounceCooldown = 0.16f;
                game.Sfx("Launch", transform.position, 0.45f);
                Charge = 0;
            }
            wasCharging = chargeHeld;
            if (!grounded) Charge = 0;
            if (BRInput.Key(KeyCode.LeftShift))
            {
                Bouncing = false;
                v.x = Mathf.MoveTowards(v.x, direction.x * walkingSpeed, dt * 35);
                v.z = Mathf.MoveTowards(v.z, direction.z * walkingSpeed, dt * 35);
            }
            else if (!Bouncing)
            {
                v.x = direction.x * walkingSpeed; v.z = direction.z * walkingSpeed;
            }
            else
            {
                v.x += direction.x * 6 * dt; v.z += direction.z * 6 * dt;
                Vector2 planar = Vector2.ClampMagnitude(new Vector2(v.x, v.z), 13);
                v.x = planar.x; v.z = planar.y;
            }
            if (grounded && v.y < 0)
            {
                if (Bouncing && groundBounces < 1 && bounceCooldown <= 0)
                {
                    v.y = 5.8f; groundBounces++; bounceCooldown = 0.18f;
                    game.Sfx("Boing", transform.position, 0.5f);
                    game.Noise(transform.position, 15);
                }
                else { v.y = -2; Bouncing = false; }
            }
            if (grounded && input.sqrMagnitude > 0 && !Bouncing && Time.time > stepTime)
            {
                game.Sfx("Step", transform.position, 0.14f, Random.Range(0.85f, 1.15f));
                stepTime = Time.time + 0.42f;
            }
            v.y -= gravity * dt;
            Velocity = v;
            CollisionFlags flags = body.Move(v * dt);
            if ((flags & CollisionFlags.Above) != 0)
            {
                Vector3 revised = Velocity; revised.y = Mathf.Min(revised.y, -2); Velocity = revised;
            }
            view.transform.localPosition = Vector3.up * (1.6f - Charge * 0.23f);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!Bouncing || bounceCooldown > 0 || Mathf.Abs(hit.normal.y) > 0.2f) return;
            Vector3 planar = new Vector3(Velocity.x, 0, Velocity.z);
            if (Vector3.Dot(planar, hit.normal) >= -0.5f) return;
            planar = Vector3.Reflect(planar, hit.normal) * 0.82f;
            Velocity = new Vector3(planar.x, Velocity.y, planar.z);
            bounceCooldown = 0.16f;
            game.Sfx("Boing", hit.point, 0.5f, Random.Range(0.9f, 1.15f));
            game.Noise(hit.point, 19);
        }

        public void Stomp()
        {
            Vector3 v = Velocity; v.y = 9.5f; Velocity = v;
            Bouncing = true; groundBounces = 0; bounceCooldown = 0.2f;
        }
    }
}
