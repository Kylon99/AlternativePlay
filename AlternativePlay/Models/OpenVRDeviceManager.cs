using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Valve.VR;

namespace AlternativePlay.Models
{
    public class OpenVRDeviceInfo
    {
        public int Index { get; set; }
        public Pose Pose { get; set; }
        public ETrackedDeviceClass DeviceClass { get; set; }
        public string Name { get; set; }
        public string Serial { get; set; }
        public string Manufacturer { get; set; }
    }

    public class OpenVRDevicePose
    {
        public int Index { get; set; }
        public ETrackedDeviceClass DeviceClass { get; set; }
        public string Serial { get; set; }

    }

    /// <summary>
    /// Manages a list of tracked devices and provides convenient functions to interact with them.
    /// </summary>
    public class OpenVRDeviceManager
    {
        private readonly CVRSystem system;

        public List<OpenVRDeviceInfo> OpenVRTrackedDevices { get; private set; } = new List<OpenVRDeviceInfo>();

        public OpenVRDeviceManager()
        {
            var error = EVRInitError.None;
            this.system = OpenVR.Init(ref error, EVRApplicationType.VRApplication_Other);

            if (error != EVRInitError.None)
            {
                AlternativePlay.Logger.Error($"Unable to initialize OpenVR with error: {error.ToString()}");
            }
        }

        /// <summary>
        /// Updates the list of valid tracked devices and their properties only.  Use <see cref="PollTrackedDevices"/> to get the
        /// poses of the devices instead.
        /// </summary>
        public void LoadTrackedDeviceProperties()
        {
            if (this.system == null) { this.OpenVRTrackedDevices = new List<OpenVRDeviceInfo>(); return; }

            // Get a list of all valid OpenVR tracked devices up to OpenVR's maximum
            this.OpenVRTrackedDevices = Enumerable.Range(0, (int)OpenVR.k_unMaxTrackedDeviceCount).Select(i =>
                new OpenVRDeviceInfo
                {
                    Index = i,
                    DeviceClass = this.system.GetTrackedDeviceClass((uint)i),
                })
                .Where(di => di.DeviceClass != ETrackedDeviceClass.Invalid)
                .ToList();

            // Populate the extra data that we need for display purposes
            this.OpenVRTrackedDevices.ForEach(di =>
            {
                var nameBuilder = new StringBuilder(120);
                var nameError = new ETrackedPropertyError();
                this.system.GetStringTrackedDeviceProperty((uint)di.Index, ETrackedDeviceProperty.Prop_ModelNumber_String, nameBuilder, 120, ref nameError);

                var serialBuilder = new StringBuilder(120);
                var serialError = new ETrackedPropertyError();
                this.system.GetStringTrackedDeviceProperty((uint)di.Index, ETrackedDeviceProperty.Prop_SerialNumber_String, serialBuilder, 120, ref serialError);

                var manufacturerBuilder = new StringBuilder(120);
                var manufacturerError = new ETrackedPropertyError();
                this.system.GetStringTrackedDeviceProperty((uint)di.Index, ETrackedDeviceProperty.Prop_ManufacturerName_String, manufacturerBuilder, 120, ref manufacturerError);

                di.Name = nameBuilder.ToString();
                di.Serial = serialBuilder.ToString();
                di.Manufacturer = manufacturerBuilder.ToString();
            });
        }

        /// <summary>
        /// Poll the current positions of all of the tracked devices. Meant to be called once per frame (Update).
        /// The OpenVR API polls all of them at once so it's more efficient to just call this even if you want one device.
        /// </summary>
        /// <remarks>
        /// Ensure that <see cref="LoadTrackedDeviceProperties"/> has been called recently to ensure the list is up to date!
        /// </remarks>
        public void PollTrackedDevices()
        {
            const float minPredictionSeconds = 0.0f;
            const float maxPredictionSeconds = 0.1f;
            const float predictionBiasSeconds = 0.0225f;

            // Calculate time to predict into the future
            float secondsSinceLastVsync = 0.0f;
            ulong pullFrameCounter = 0;
            this.system.GetTimeSinceLastVsync(ref secondsSinceLastVsync, ref pullFrameCounter);

            ETrackedPropertyError error = ETrackedPropertyError.TrackedProp_Success;
            float displayFrequency = this.system.GetFloatTrackedDeviceProperty(OpenVR.k_unTrackedDeviceIndex_Hmd, ETrackedDeviceProperty.Prop_DisplayFrequency_Float, ref error);
            float frameDuration = 1.0f / displayFrequency;
            float fVsyncToPhotons = this.system.GetFloatTrackedDeviceProperty(OpenVR.k_unTrackedDeviceIndex_Hmd, ETrackedDeviceProperty.Prop_SecondsFromVsyncToPhotons_Float, ref error);

            float predictedSecondsFromNow = frameDuration - secondsSinceLastVsync + fVsyncToPhotons;
            predictedSecondsFromNow += predictionBiasSeconds;

            if (predictedSecondsFromNow < minPredictionSeconds) { predictedSecondsFromNow = minPredictionSeconds; }
            if (predictedSecondsFromNow > maxPredictionSeconds) { predictedSecondsFromNow = maxPredictionSeconds; }

            // Get all tracked device poses from OpenVR API
            TrackedDevicePose_t[] trackedDevicePoseArray = new TrackedDevicePose_t[OpenVR.k_unMaxTrackedDeviceCount];
            this.system.GetDeviceToAbsoluteTrackingPose(ETrackingUniverseOrigin.TrackingUniverseStanding, predictedSecondsFromNow, trackedDevicePoseArray);

            foreach (var device in this.OpenVRTrackedDevices)
            {
                var polledDevice = trackedDevicePoseArray[device.Index];
                Vector3 position = polledDevice.mDeviceToAbsoluteTracking.GetPosition();
                Quaternion rotation = polledDevice.mDeviceToAbsoluteTracking.GetRotation();
                device.Pose = new Pose(position, rotation);
            }
        }

        /// <summary>
        /// Gets the Pose of a tracked device given the serial string
        /// </summary>
        /// <param name="serial">The serial number of the tracked device</param>
        /// <returns>A pose containing the position and rotation of the tracked device</returns>
        public Pose? GetPoseFromSerial(string serial)
        {
            var device = this.OpenVRTrackedDevices.FirstOrDefault(i => i.Serial == serial);
            if (device == null) { return null; }

            return device.Pose;
        }

        public Pose? GetPoseFromLeftController()
        {
            uint index = this.system.GetTrackedDeviceIndexForControllerRole(ETrackedControllerRole.LeftHand);
            var device = this.OpenVRTrackedDevices.ElementAtOrDefault((int)index);

            if (device == null) { return null; }

            return device.Pose;
        }

        public Pose? GetPoseFromRightController()
        {
            uint index = this.system.GetTrackedDeviceIndexForControllerRole(ETrackedControllerRole.RightHand);
            var device = this.OpenVRTrackedDevices.ElementAtOrDefault((int)index);

            if (device == null) { return null; }

            return device.Pose;
        }

        /// <summary>
        /// This method calls on <see cref="GetTrackedObjectPose(Pose, Pose, Pose)"/> to compute the tracked position
        /// given the serial number of the tracker.
        /// </summary>
        /// <param name="serial">The serial of the tracked device to use as the basis</param>
        /// <param name="objectPose">The pose of the object's world location at the tiem of calibration</param>
        /// <param name="calibratedPose">The pose of the tracked device at the time of calibration</param>
        /// <returns>A pose containing the new position and rotation of the tracked object.  Null if the tracked
        /// device could not be found.</returns>

        public Pose? GetTrackedObjectPoseBySerial(string serial, Pose objectPose, Pose calibratedPose)
        {
            // Get the current tracker position
            var currentDevicePose = this.GetPoseFromSerial(serial);
            if (currentDevicePose == null) { return null; }

            return GetTrackedObjectPose(objectPose, calibratedPose, currentDevicePose.Value);
        }

        /// <summary>
        /// This method computes the new <see cref="Pose"/> of a tracked object, given its original Pose, 
        /// the original calibrated Pose of the the tracked device, and the current tracked device's Pose.
        /// In essense this provides the code to track an object using a tracked device
        /// </summary>
        /// <param name="objectPose">The pose of the object's world location at the time of calibration</param>
        /// <param name="calibratedPose">The pose of the tracked device at the time of calibration</param>
        /// <param name="devicePose">The current pose of the device that is doing the tracking</param>
        /// <returns>A pose containing the new position and rotation of the tracked object.</returns>
        public static Pose GetTrackedObjectPose(Pose objectPose, Pose calibratedPose, Pose devicePose)
        {
            Pose result;

            // Apply the diff of rotation from the calibrated position and the current position to the original rotation of the object
            Quaternion rotationDiff = devicePose.rotation * Quaternion.Inverse(calibratedPose.rotation); // Unity and everyone uses inverse order rotation multiplication
            result.rotation = rotationDiff * objectPose.rotation;

            // Calculate the diff in position due to tracker rotation
            Vector3 originTrackerDiff = objectPose.position - calibratedPose.position;
            Vector3 rotatedOriginTrackerDiff = rotationDiff * originTrackerDiff;
            Vector3 positionDiffFromRotation = rotatedOriginTrackerDiff - originTrackerDiff; // The change in position due to rotation

            // Apply the diff from the calibrated position and the current to the original object position
            Vector3 totalPositionDiff = calibratedPose.position - devicePose.position;
            result.position = objectPose.position - totalPositionDiff + positionDiffFromRotation;

            return result;
        }
    }
}