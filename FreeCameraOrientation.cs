using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Movement;
using PerfectRandom.Sulfur.Core.Units;
using UnityEngine;

namespace DevModeQoL
{
    /// <summary>
    /// Hands the view direction over between the player camera and the developer free camera.
    ///
    /// The game already copies the player camera rotation onto the dev camera transform when the
    /// overlay turns on, but <c>ExtendedCameraController</c> keeps its own pitch/yaw state and
    /// rewrites the transform on the next frame, so the assignment is lost. Turning the overlay
    /// off restores the cached player position but never the cached view direction.
    ///
    /// This type is the only owner of the "was the player teleported during this free camera
    /// session" flag; the Harmony patches only forward the game's own lifecycle events to it.
    /// </summary>
    internal sealed class FreeCameraOrientation
    {
        /// <summary>True once T moved the player's return position during the current session.</summary>
        private bool teleportRequested;

        /// <summary>Free camera turned on: continue looking where the player was looking.</summary>
        public void OnFreeCameraEnabled(DevToolsManager manager)
        {
            teleportRequested = false;

            if (!Plugin.InheritOrientationOnEnter.Value)
            {
                return;
            }

            Player player = GetPlayer();
            if (player == null)
            {
                return;
            }

            ExtendedCameraController devCameraController = ResolveDevCameraController(manager);
            if (devCameraController == null)
            {
                Plugin.Log.LogWarning("Free camera controller not found; entry orientation left untouched.");
                return;
            }

            Transform playerView = GetPlayerViewTransform(player);
            if (playerView == null)
            {
                Plugin.Log.LogWarning("Player view transform not found; entry orientation left untouched.");
                return;
            }

            if (Plugin.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo("Free camera entry: view " + Describe(playerView) + " "
                    + Describe(playerView.forward)
                    + ", cameraRoot " + (player.cameraRoot != null ? Describe(player.cameraRoot.forward) : "none")
                    + ", target " + Describe(devCameraController.transform)
                    + ", camera " + Describe(manager.GetCamera().transform) + ".");
            }

            if (ApplyLookDirection(devCameraController, playerView.forward))
            {
                Plugin.LogVerbose("Free camera now faces "
                    + Describe(devCameraController.transform.forward) + ".");
            }
        }

        /// <summary>T was pressed: the player will return to the spot the dev camera was aiming at.</summary>
        public void OnTeleportRequested()
        {
            // Holding the teleport key repeats the game's own call, so only report the first one.
            if (teleportRequested)
            {
                return;
            }

            teleportRequested = true;
            Plugin.LogVerbose("Teleport requested; the player view direction will follow the free camera on exit.");
        }

        /// <summary>
        /// Free camera turned off. The view direction is only handed back when the player was
        /// teleported, because otherwise the player returns to a spot that can be far away from
        /// the free camera and the free camera direction would be meaningless there.
        /// </summary>
        public void OnFreeCameraDisabled(DevToolsManager manager)
        {
            bool teleported = teleportRequested;
            teleportRequested = false;

            if (!teleported || !Plugin.InheritOrientationOnExit.Value)
            {
                return;
            }

            Camera devCamera = manager.GetCamera();
            if (devCamera == null)
            {
                return;
            }

            Player player = GetPlayer();
            if (player == null || player.playerCamController == null)
            {
                return;
            }

            if (ApplyLookDirection(player.playerCamController, devCamera.transform.forward))
            {
                Plugin.LogVerbose("Player view direction inherited from the free camera "
                    + Describe(devCamera.transform.forward) + ".");
            }
        }

        /// <summary>Forgets the session state, e.g. when the plugin is torn down.</summary>
        public void Reset()
        {
            teleportRequested = false;
        }

        private static Player GetPlayer()
        {
            GameManager gameManager = StaticInstance<GameManager>.Instance;
            if (gameManager == null)
            {
                return null;
            }

            Player player = gameManager.PlayerScript;
            return player != null ? player : null;
        }

        /// <summary>
        /// The transform that carries the player's look rotation. That is the one the player's
        /// camera controller rotates, which is also what <c>Player.DirectionLooking</c> reads
        /// through <c>cameraControls</c>.
        ///
        /// Deliberately not <c>Player.cameraRoot</c>: the game samples it when it positions the dev
        /// camera, but it is the animated camera bob anchor, so its rotation is not the direction
        /// the player is aiming at.
        /// </summary>
        private static Transform GetPlayerViewTransform(Player player)
        {
            if (player.playerCamController != null)
            {
                return player.playerCamController.transform;
            }

            return player.cameraControls != null ? player.cameraControls : null;
        }

        private static string Describe(Vector3 direction)
        {
            return "(" + direction.x.ToString("0.00") + ", " + direction.y.ToString("0.00") + ", "
                + direction.z.ToString("0.00") + ")";
        }

        private static string Describe(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }

        /// <summary>
        /// The dev camera and its controller live on the same object in the dev tools prefab; the
        /// parent lookup and the serialized field are fallbacks in case that ever changes.
        /// </summary>
        private static ExtendedCameraController ResolveDevCameraController(DevToolsManager manager)
        {
            Camera devCamera = manager.GetCamera();
            if (devCamera == null)
            {
                return null;
            }

            ExtendedCameraController controller = devCamera.GetComponent<ExtendedCameraController>();
            if (controller == null)
            {
                controller = devCamera.GetComponentInParent<ExtendedCameraController>();
            }

            if (controller == null)
            {
                controller = DevToolsInternals.GetCameraController(manager);
            }

            return controller;
        }

        /// <summary>
        /// Points a camera controller along <paramref name="worldDirection"/>. Uses the game's own
        /// <c>RotateTowardDirection</c>, which also refreshes the controller's internal pitch/yaw so
        /// the next look input continues from the new direction instead of snapping back.
        /// </summary>
        private static bool ApplyLookDirection(ExtendedCameraController controller, Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < 1e-6f)
            {
                return false;
            }

            controller.RotateTowardDirection(ClampPitch(controller, worldDirection.normalized));
            return true;
        }

        /// <summary>
        /// Keeps the requested direction inside the controller's own pitch limits so the first look
        /// input afterwards does not snap the camera back to the limit.
        /// </summary>
        private static Vector3 ClampPitch(ExtendedCameraController controller, Vector3 worldDirection)
        {
            Transform parent = controller.transform.parent;
            Vector3 localDirection = parent != null
                ? parent.InverseTransformDirection(worldDirection)
                : worldDirection;

            // Unity's euler X grows downwards, which is the sign convention CameraController uses.
            float pitch = -Mathf.Asin(Mathf.Clamp(localDirection.y, -1f, 1f)) * Mathf.Rad2Deg;
            float clampedPitch = Mathf.Clamp(pitch, -controller.upperVerticalLimit, controller.lowerVerticalLimit);
            if (Mathf.Abs(clampedPitch - pitch) < 0.01f)
            {
                return worldDirection;
            }

            float yaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
            Vector3 clampedLocal = Quaternion.Euler(clampedPitch, yaw, 0f) * Vector3.forward;
            return parent != null ? parent.TransformDirection(clampedLocal) : clampedLocal;
        }
    }
}
