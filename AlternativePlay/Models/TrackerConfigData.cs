using Newtonsoft.Json;
using System;
using UnityEngine;
using Valve.VR;

namespace AlternativePlay.Models
{
    public enum OpenXRSelection
    {
        None = 0,
        HeadDevice,
        HeadCenterEye,
        LeftHandDevice,
        LeftHandPointer,
        RightHandDevice,
        RightHandPointer,
    }

    [Serializable]
    public class TrackerConfigData
    {
        [NonSerialized]
        public const string NoTrackerText = "Default";

        [NonSerialized]
        public const string NoTrackerHoverHint = "Not using any tracked devices";

        public OpenXRSelection OpenXRSelection { get; set; } = OpenXRSelection.None;
        public string Serial { get; set; }
        public string Icon { get; set; }
        public string FullName { get; set; }

        /// <summary>
        /// The positional offset chosen by the user
        /// </summary>
        [JsonConverter(typeof(Vector3Converter))]
        public Vector3 Position { get; set; }

        /// <summary>
        /// The rotational offset chosen by the user
        /// </summary>
        [JsonConverter(typeof(Vector3Converter))]
        public Vector3 EulerAngles { get; set; }

        public bool HasTrackerSelection()
        {
            return this.OpenXRSelection != OpenXRSelection.None || !String.IsNullOrWhiteSpace(this.Serial);
        }

        public bool HasXRSelection()
        {
            return this.OpenXRSelection != OpenXRSelection.None;
        }

        public bool HasVRSelection()
        {
            return !String.IsNullOrWhiteSpace(this.Serial);
        }

        public static string MapXRDeviceTypeToName(OpenXRSelection deviceType)
        {
            switch (deviceType)
            {
                case OpenXRSelection.HeadDevice:
                    return "Head Device";

                case OpenXRSelection.HeadCenterEye:
                    return "Head Center Eye";

                case OpenXRSelection.LeftHandDevice:
                    return "Left Hand";

                case OpenXRSelection.LeftHandPointer:
                    return "Left Pointer";

                case OpenXRSelection.RightHandDevice:
                    return "Right Hand";

                case OpenXRSelection.RightHandPointer:
                    return "Right Pointer";

                default:
                    return IconNames.Empty;
            }
        }

        public static string MapXRDeviceTypeToIcon(OpenXRSelection deviceType)
        {
            switch (deviceType)
            {
                case OpenXRSelection.HeadDevice:
                case OpenXRSelection.HeadCenterEye:
                    return IconNames.HMD;

                case OpenXRSelection.LeftHandDevice:
                case OpenXRSelection.LeftHandPointer:
                    return IconNames.LeftController;

                case OpenXRSelection.RightHandDevice:
                case OpenXRSelection.RightHandPointer:
                    return IconNames.RightController;

                default:
                    return IconNames.Empty;
            }
        }

        public static string MapVRDeviceTypeToIcon(ETrackedDeviceClass deviceType)
        {
            switch (deviceType)
            {
                case ETrackedDeviceClass.HMD:
                    return IconNames.HMD;

                case ETrackedDeviceClass.Controller:
                    return IconNames.Controller;

                case ETrackedDeviceClass.GenericTracker:
                    return IconNames.Tracker;

                case ETrackedDeviceClass.TrackingReference:
                    return IconNames.TrackingReference;

                case ETrackedDeviceClass.Invalid:
                case ETrackedDeviceClass.DisplayRedirect:
                case ETrackedDeviceClass.Max:
                default:
                    return IconNames.Empty;
            }
        }

        /// <summary>
        /// Returns a deep copy of the given <see cref="TrackerConfigData"/>
        /// </summary>
        /// <param name="tracker">The tracker to copy</param>
        /// <returns>A deep copy of the given <see cref="TrackerConfigData"/></returns>
        public static TrackerConfigData Clone(TrackerConfigData tracker)
        {
            return new TrackerConfigData
            {
                OpenXRSelection = tracker.OpenXRSelection,
                Serial = tracker.Serial,
                Icon = tracker.Icon,
                FullName = tracker.FullName,
                Position = tracker.Position,
                EulerAngles = tracker.EulerAngles,
            };
        }

        /// <summary>
        /// Performs a deep copy from the source <see cref="TrackerConfigData"/> to the target 
        /// without destroying the target's reference
        /// </summary>
        /// <param name="source">The <see cref="TrackerConfigData"/> to copy from</param>
        /// <param name="target"><see cref="TrackerConfigData"/> to copy to</param>
        public static void Copy(TrackerConfigData source, TrackerConfigData target)
        {
            target.OpenXRSelection = source.OpenXRSelection;
            target.Serial = source.Serial;
            target.Icon = source.Icon;
            target.FullName = source.FullName;
            target.Position = source.Position;
            target.EulerAngles = source.EulerAngles;
        }
    }
}
