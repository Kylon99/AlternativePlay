using AlternativePlay.HarmonyPatches;
using AlternativePlay.Models;
using System;
using UnityEngine;
using Zenject;

namespace AlternativePlay
{
    /// <summary>
    /// Responsible for maintaining and tracking the sabers to the controller or tracker
    /// positions on each Update() frame.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SaberDeviceManager : MonoBehaviour
    {
#pragma warning disable CS0649
        [Inject]
        private TrackedDeviceManager trackedDeviceManager;
#pragma warning restore CS0649

        private SaberManager saberManager;
        private GameObject playerOrigin;

        private Pose leftSaberLocalPose;
        private Pose rightSaberLocalPose;

        private void Start()
        {
            this.trackedDeviceManager.LoadTrackedDeviceProperties();
            this.saberManager = MultiplayerLocalActivePlayerGameplayManagerPatch.multiplayerSaberManager ?? FindFirstObjectByType<SaberManager>();
            this.playerOrigin = GameObject.Find("LocalPlayerGameCore/Origin");

            if (this.saberManager == null) { return; }

            this.leftSaberLocalPose = GetLocalPose(this.saberManager.leftSaber.transform);
            this.rightSaberLocalPose = GetLocalPose(this.saberManager.rightSaber.transform);
        }

        private void Update()
        {
            this.trackedDeviceManager.PollTrackedDevices();
        }

        /// <summary>
        /// Gets the pose for the given tracker config data or else it falls back to the
        /// left controller pose. This method accounts for Room Adjust and Noodle Extensions
        /// changing viewpoint functionality.
        /// </summary>
        public Pose GetLeftSaberPose(TrackerConfigData configData)
        {
            return this.GetTrackerSaberPose(configData) ??
                this.AdjustForPlayerOrigin(this.trackedDeviceManager.GetPoseFromLeftController() ?? Pose.identity);
        }

        /// <summary>
        /// Gets the pose for the given tracker config data or else it falls back to the
        /// right controller pose. This method accounts for Room Adjust and Noodle Extensions
        /// changing viewpoint functionality.
        /// </summary>
        public Pose GetRightSaberPose(TrackerConfigData configData)
        {
            return this.GetTrackerSaberPose(configData) ??
                this.AdjustForPlayerOrigin(this.trackedDeviceManager.GetPoseFromRightController() ?? Pose.identity);
        }

        /// <summary>
        /// Moves the left saber to the given <see cref="Pose"/>
        /// </summary>
        public void SetLeftSaberPose(Pose pose)
        {
            if (this.saberManager == null) return;

            this.saberManager.leftSaber.transform.position = pose.position;
            this.saberManager.leftSaber.transform.rotation = pose.rotation;

            if (MultiplayerLocalActivePlayerGameplayManagerPatch.multiplayerSaberManager)
                MultiplayerSyncStateManagerPatch.SetMultiplayerLeftSaberPose(pose);
        }

        /// <summary>
        /// Moves the right saber to the given <see cref="Pose"/>
        /// </summary>
        public void SetRightSaberPose(Pose pose)
        {
            if (this.saberManager == null) return;

            this.saberManager.rightSaber.transform.position = pose.position;
            this.saberManager.rightSaber.transform.rotation = pose.rotation;

            if (MultiplayerLocalActivePlayerGameplayManagerPatch.multiplayerSaberManager)
                MultiplayerSyncStateManagerPatch.SetMultiplayerRightSaberPose(pose);
        }

        /// <summary>
        /// Restores each split saber to its tracked device or its normal in-game controller pose.
        /// </summary>
        public void SetSplitSabers(TrackerConfigData leftTracker, TrackerConfigData rightTracker)
        {
            if (this.saberManager == null) { return; }

            Pose leftPose = this.GetTrackerSaberPose(leftTracker) ??
                GetGameSaberPose(this.saberManager.leftSaber.transform, this.leftSaberLocalPose) ??
                this.GetLeftSaberPose(null);
            Pose rightPose = this.GetTrackerSaberPose(rightTracker) ??
                GetGameSaberPose(this.saberManager.rightSaber.transform, this.rightSaberLocalPose) ??
                this.GetRightSaberPose(null);

            this.SetLeftSaberPose(leftPose);
            this.SetRightSaberPose(rightPose);
        }

        /// <summary>
        /// Disables all the renders in the left saber.  You may have to await or 
        /// yield return for 0.1f seconds before this method will work properly
        /// </summary>
        public void DisableLeftSaberMesh()
        {
            var saberRenderers = this.saberManager.leftSaber.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in saberRenderers) { r.enabled = false; }
        }

        /// <summary>
        /// Disables all the renders in the right saber.  You may have to await or 
        /// yield return for 0.1f seconds before this method will work properly
        /// </summary>
        public void DisableRightSaberMesh()
        {
            var saberRenderers = this.saberManager.rightSaber.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in saberRenderers) { r.enabled = false; }
        }

        private Pose? GetTrackerSaberPose(TrackerConfigData configData)
        {
            if (String.IsNullOrWhiteSpace(configData?.Serial)) { return null; }

            Pose? trackerPose = this.trackedDeviceManager.GetPoseFromSerial(configData.Serial);
            if (!trackerPose.HasValue) { return null; }

            return Utilities.CalculatePoseFromTrackerData(configData, this.AdjustForPlayerOrigin(trackerPose.Value));
        }

        private static Pose GetLocalPose(Transform saber)
        {
            return new Pose(saber.localPosition, saber.localRotation);
        }

        private static Pose? GetGameSaberPose(Transform saber, Pose localPose)
        {
            Transform parent = saber.parent;
            if (parent == null || !parent.TryGetComponent<VRController>(out var controller) || !controller.isActiveAndEnabled)
            {
                return null;
            }

            // EasyOffset adjusts the controller transform, which already includes the room transform.
            return new Pose(parent.TransformPoint(localPose.position), parent.rotation * localPose.rotation);
        }

        /// <summary>
        /// Adjusts any pose according to the player's position in Beat Saber into 
        /// the return pose. This accounts for Beat Saber's Room Adjust and Noodle Extensions
        /// viewpoint change functionality.
        /// </summary>
        private Pose AdjustForPlayerOrigin(Pose pose)
        {
            Pose newDevicePose = pose;
            if (this.playerOrigin != null)
            {
                // Adjust for room rotation and noodle extensions player movement as well
                newDevicePose.position = this.playerOrigin.transform.rotation * pose.position;
                newDevicePose.position += this.playerOrigin.transform.position;
                newDevicePose.position.x *= this.playerOrigin.transform.localScale.x;
                newDevicePose.position.y *= this.playerOrigin.transform.localScale.y;
                newDevicePose.position.z *= this.playerOrigin.transform.localScale.z;
                newDevicePose.rotation = this.playerOrigin.transform.rotation * pose.rotation;
            }

            return newDevicePose;
        }
    }
}
