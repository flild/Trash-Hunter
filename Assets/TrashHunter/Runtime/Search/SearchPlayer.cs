using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class SearchPlayer : MonoBehaviour
    {
        private const float JumpHeight = 0.95f;
        private const float GravityMultiplier = 2.4f;
        private const float SprintMultiplier = 1.65f;
        private const float ExhaustedSprintMultiplier = 0.8f;
        private const float GroundSpeed = -2f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float mouseSensitivity = 0.11f;

        private readonly List<Collider> supports = new();
        private CharacterController controller;
        private Light flashlight;
        private float pitch;
        private float verticalSpeed;
        private bool stableSupport;
        private bool survivalCameraActive;
        private float debtSpeedMultiplier = 1f;
        private float exhaustionSprintMultiplier = 1f;

        public Camera ViewCamera => viewCamera;
        internal float FoodSpeedMultiplier { get; set; } = 1f;
        internal bool Sprinting { get; private set; }

        internal void PresentSurvival(RunSnapshot run, bool sway, bool vomitScene)
        {
            var swaying = sway && (run.poisonSeconds > 0 || run.debtBeaten);
            var vomiting = vomitScene && run.vomitSeconds > 0;
            if (swaying || vomiting || survivalCameraActive)
            {
                var roll = swaying ? Mathf.Sin(Time.time * 2.4f) * 1.4f : 0f;
                var dip = vomiting ? Mathf.Sin(Mathf.PI * run.vomitSeconds / Survival.VomitDuration) * 12f : 0f;
                viewCamera.transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch + dip, -82f, 82f), 0f, roll);
            }
            survivalCameraActive = swaying || vomiting;
            FoodSpeedMultiplier = run.boostSeconds > 0 ? Survival.BoostMultiplier : 1f;
            debtSpeedMultiplier = run.debtBeaten ? .8f : 1f;
            exhaustionSprintMultiplier = run.exhaustedStart ? ExhaustedSprintMultiplier : 1f;
        }

        internal void PresentDebtImpact(float impact, float fall, bool sway)
        {
            var dip = sway ? impact * 9f + fall * 32f : 0f;
            var roll = sway ? impact * -8f + fall * 16f : 0f;
            viewCamera.transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch + dip, -82f, 82f), 0f, roll);
        }

        private void Awake() => controller = GetComponent<CharacterController>();

        internal void UpdateFlashlight(Keyboard keys)
        {
            if (keys?.fKey.wasPressedThisFrame != true)
                return;

            if (flashlight != null)
            {
                flashlight.enabled = !flashlight.enabled;
                return;
            }

            var beam = new GameObject("Player Flashlight");
            beam.transform.SetParent(viewCamera.transform, false);
            beam.transform.localPosition = new Vector3(.075f, -.06f, .045f);
            flashlight = beam.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.color = new Color(1f, .97f, .91f);
            flashlight.intensity = 2.4f;
            flashlight.range = 6f;
            flashlight.spotAngle = 56f;
            flashlight.innerSpotAngle = 27f;
            flashlight.shadows = LightShadows.Soft;
            flashlight.shadowNearPlane = .05f;
            flashlight.shadowBias = .025f;
            flashlight.shadowNormalBias = .15f;
        }

        public void Place(Transform marker) => Restore(PoseAt(marker));

        internal static PlayerPose PoseAt(Transform marker) => new()
        {
            position = marker.position,
            yaw = marker.eulerAngles.y,
            pitch = Mathf.DeltaAngle(0f, marker.eulerAngles.x)
        };

        internal PlayerPose Capture(bool inside) => new()
        {
            position = transform.position,
            yaw = transform.eulerAngles.y,
            pitch = pitch,
            inside = inside
        };

        internal void Restore(PlayerPose pose)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(pose.position, Quaternion.Euler(0f, pose.yaw, 0f));
            controller.enabled = true;
            supports.Clear();
            verticalSpeed = 0f;
            stableSupport = false;
            Sprinting = false;
            pitch = pose.pitch;
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void Move(Keyboard keys, Vector2 mouseDelta, bool pushingCart = false)
        {
            transform.Rotate(Vector3.up, mouseDelta.x * mouseSensitivity);
            pitch = Mathf.Clamp(pitch - mouseDelta.y * mouseSensitivity, -82f, 82f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            var input = Vector2.zero;
            if (keys != null)
            {
                input.x = Axis(keys.dKey.isPressed, keys.aKey.isPressed);
                input.y = Axis(keys.wKey.isPressed, keys.sKey.isPressed);
            }
            input = Vector2.ClampMagnitude(input, 1f);
            var grounded = controller.isGrounded && verticalSpeed <= 0f;
            var gravity = Physics.gravity.y * GravityMultiplier;
            if (!pushingCart && grounded && stableSupport && keys?.spaceKey.wasPressedThisFrame == true)
                verticalSpeed = Mathf.Sqrt(-2f * gravity * JumpHeight);
            else
                verticalSpeed = grounded ? GroundSpeed : verticalSpeed + gravity * Time.deltaTime;

            var velocity = (transform.right * input.x + transform.forward * input.y) * moveSpeed * debtSpeedMultiplier;
            Sprinting = !pushingCart && input.sqrMagnitude > 0f &&
                (keys?.leftShiftKey.isPressed == true || keys?.rightShiftKey.isPressed == true);
            if (pushingCart)
                velocity *= 0.55f;
            else if (Sprinting)
                velocity *= SprintMultiplier * FoodSpeedMultiplier * exhaustionSprintMultiplier;
            velocity.y = verticalSpeed;
            supports.Clear();
            stableSupport = false;
            var contacts = controller.Move(velocity * Time.deltaTime);
            if ((contacts & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
        }

        internal bool IsSupportedBy(Collider shape) => controller.isGrounded && supports.Contains(shape);

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad))
                return;
            var body = hit.rigidbody;
            if (body != null)
                supports.Add(hit.collider);
            stableSupport |= body == null || body.isKinematic || body.GetPointVelocity(hit.point).sqrMagnitude < 0.09f;
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);
    }
}
