using UnityEngine;
using UnityEngine.XR;

namespace AlternativePlay.Models
{
    /// <summary>
    /// A class for managing and polling the OpenXR devices
    /// </summary>
    public class OpenXRDeviceManager
    {
        private static InputFeatureUsage<Vector3> CommonUsagePointerPosition = new InputFeatureUsage<Vector3>("PointerPosition");
        private static InputFeatureUsage<Quaternion> CommonUsagePointerRotation = new InputFeatureUsage<Quaternion>("PointerRotation");

        public Pose? GetPoseFromOpenXRSelection(OpenXRSelection selection)
        {
            if (selection == OpenXRSelection.None) return null;

            // Get the Input Device first
            InputDevice device;
            switch (selection)
            {
                case OpenXRSelection.HeadDevice:
                case OpenXRSelection.HeadCenterEye:
                default:
                    device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                    break;
                case OpenXRSelection.LeftHandDevice:
                case OpenXRSelection.LeftHandPointer:
                    device = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                    break;
                case OpenXRSelection.RightHandDevice:
                case OpenXRSelection.RightHandPointer:
                    device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                    break;
            }

            // Get the Feature for this selection
            InputFeatureUsage<Vector3> positionFeature;
            InputFeatureUsage<Quaternion> rotationFeature;
            switch (selection)
            {
                case OpenXRSelection.HeadDevice:
                case OpenXRSelection.LeftHandDevice:
                case OpenXRSelection.RightHandDevice:
                default:
                    positionFeature = CommonUsages.devicePosition;
                    rotationFeature = CommonUsages.deviceRotation;
                    break;
                case OpenXRSelection.HeadCenterEye:
                    positionFeature = CommonUsages.centerEyePosition;
                    rotationFeature = CommonUsages.centerEyeRotation;
                    break;
                case OpenXRSelection.LeftHandPointer:
                case OpenXRSelection.RightHandPointer:
                    positionFeature = OpenXRDeviceManager.CommonUsagePointerPosition;
                    rotationFeature = OpenXRDeviceManager.CommonUsagePointerRotation;
                    break;
            }

            device.TryGetFeatureValue(positionFeature, out Vector3 position);
            device.TryGetFeatureValue(rotationFeature, out Quaternion rotation);

            return new Pose(position, rotation);
        }
    }
}