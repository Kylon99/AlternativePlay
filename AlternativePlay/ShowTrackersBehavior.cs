using AlternativePlay.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Zenject;

namespace AlternativePlay
{
    public class ShowTrackersBehavior : MonoBehaviour
    {
#pragma warning disable CS0649
        [Inject]
        private OpenXRDeviceManager openXRDeviceManager;
        [Inject]
        private OpenVRDeviceManager openVRDeviceManager;
        [Inject]
        private AssetLoaderBehavior assetLoaderBehavior;
        [Inject]
        private SettingsManager settingsManager;
#pragma warning restore CS0649

        private bool showTrackers;
        private TrackerConfigData selectedTracker;
        private List<TrackerInstance> trackerInstances;
        private GameObject saberInstance;

        /// <summary>
        /// Begins showing the OpenXR tracked devices
        /// </summary>
        public void EnableShowXRTrackers()
        {
            this.RemoveAllInstances();

            // Populate the list of tracker instances with OpenXRSelection entries
            var xrSelectionList = Enum.GetValues(typeof(OpenXRSelection)).Cast<OpenXRSelection>().Skip(1).ToList();
            this.trackerInstances = xrSelectionList.Select(s => new TrackerInstance
            {
                Instance = GameObject.Instantiate(this.assetLoaderBehavior.TrackerPrefab),
                OpenXRSelection = s,
                Serial = null,
                Selected = selectedTracker != null ? selectedTracker.OpenXRSelection == s : false,
            }).ToList();

            this.trackerInstances.ForEach(t => t.Instance.SetActive(true));
            this.saberInstance = GameObject.Instantiate(this.assetLoaderBehavior.SaberPrefab);
            this.showTrackers = true;
            this.enabled = true;
        }

        /// <summary>
        /// Begins showing the OpenVR tracked devices
        /// </summary>
        public void EnableShowOpenVRTrackers()
        {
            this.RemoveAllInstances();

            // Populate the list of tracker instances with OpenVR devices
            this.openVRDeviceManager.LoadTrackedDeviceProperties();
            this.trackerInstances = this.openVRDeviceManager.OpenVRTrackedDevices.Select(deviceInfo => new TrackerInstance
            {
                Instance = GameObject.Instantiate(this.assetLoaderBehavior.TrackerPrefab),
                OpenXRSelection = OpenXRSelection.None,
                Serial = deviceInfo.Serial,
                Selected = selectedTracker != null ? selectedTracker.Serial == deviceInfo.Serial : false,
            }).ToList();

            this.trackerInstances.ForEach(t => t.Instance.SetActive(true));
            this.saberInstance = GameObject.Instantiate(this.assetLoaderBehavior.SaberPrefab);
            this.showTrackers = true;
            this.enabled = true;
        }

        /// <summary>
        /// Hides all trackers and prevents rendering
        /// </summary>
        public void DisableShowTrackers()
        {
            this.showTrackers = false;
            this.RemoveAllInstances();

            this.enabled = false;
        }

        /// <summary>
        /// Sets the tracker configuration that is being set by the user.
        /// </summary>
        /// <param name="tracker">The tracker that is being selected.</param>
        public void SetSelectedTracker(TrackerConfigData tracker)
        {
            this.selectedTracker = tracker;
        }

        private void Update()
        {
            if (!this.showTrackers || this.trackerInstances == null || this.trackerInstances.Count == 0) return;

            // Update all the tracker game objects based on tracked device poses
            this.openVRDeviceManager.PollTrackedDevices();
            foreach (var tracker in this.trackerInstances)
            {
                Pose trackerPose = (tracker.OpenXRSelection != OpenXRSelection.None
                    ? this.openXRDeviceManager.GetPoseFromOpenXRSelection(tracker.OpenXRSelection)
                    : this.openVRDeviceManager.GetPoseFromSerial(tracker.Serial))
                    ?? new Pose();

                trackerPose = this.AdjustForRoomRotation(trackerPose);

                tracker.Instance.transform.position = trackerPose.position;
                tracker.Instance.transform.rotation = trackerPose.rotation;
            }

            var selectedTrackerInstance = this.trackerInstances.Find(t => t.Selected);
            if (selectedTrackerInstance == null)
            {
                // No selected tracker so disable the saber
                this.saberInstance.SetActive(false);
                return;
            }

            // Transform the Saber according to the Tracker Config Data
            Pose selectedTrackerPose = new Pose(
                selectedTrackerInstance.Instance.transform.position,
                selectedTrackerInstance.Instance.transform.rotation);

            Pose pose = Utilities.CalculatePoseFromTrackerData(this.selectedTracker, selectedTrackerPose);
            this.saberInstance.transform.position = pose.position;
            this.saberInstance.transform.rotation = pose.rotation;

            this.saberInstance.SetActive(true);
        }

        /// <summary>
        /// Given any pose this method returns a new pose that is adjusted for the Beat Saber
        /// Room Rotation.
        /// </summary>
        private Pose AdjustForRoomRotation(Pose pose)
        {
            var roomCenter = this.settingsManager.settings.room.center;
            var roomRotation = Quaternion.Euler(0, this.settingsManager.settings.room.rotation, 0);

            Pose result = pose;
            result.position = roomRotation * pose.position;
            result.position += new Vector3(roomCenter.x, roomCenter.y, roomCenter.z);
            result.rotation = roomRotation * pose.rotation;
            return result;
        }

        // Deletes all the instances and all the locally stored tracker instances data
        private void RemoveAllInstances()
        {
            if (this.trackerInstances != null) this.trackerInstances.ForEach(t => GameObject.Destroy(t.Instance));
            this.trackerInstances = null;

            if (this.saberInstance != null) GameObject.Destroy(this.saberInstance);
            this.saberInstance = null;
        }

        /// <summary>
        /// Represents device information paired with a GameObject to display its location
        /// </summary>
        private class TrackerInstance
        {
            public GameObject Instance { get; set; }
            public bool Selected { get; set; }
            public OpenXRSelection OpenXRSelection { get; set; }
            public string Serial { get; set; }
        }
    }
}
