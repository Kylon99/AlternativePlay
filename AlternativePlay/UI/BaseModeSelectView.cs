using AlternativePlay.Models;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using IPA.Config.Data;
using Newtonsoft.Json;
using System;
using Zenject;

namespace AlternativePlay.UI
{
    /// <summary>
    /// This implements common items of the Mode Selection view classes.  For example it implements the display 
    /// of the selected trackers below the mode specific options.
    /// </summary>
    public abstract class BaseModeSelectView : BSMLAutomaticViewController
    {
        protected PlayModeSettings settings;

#pragma warning disable CS0649
        [Inject]
        protected Configuration configuration;
        [Inject]
        protected AlternativePlayMainFlowCoordinator mainFlowCoordinator;
#pragma warning restore CS0649

        public void SetPlayModeSettings(PlayModeSettings Settings)
        {
            this.settings = Settings;
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);
            this.NotifyPropertyChanged(nameof(this.Name));
            this.UpdateAllValues();
            this.SetTrackerText();
        }

        protected abstract void UpdateAllValues();

        [UIValue(nameof(Name))]
        public string Name
        {
            get
            {
                return !String.IsNullOrWhiteSpace(this.settings.Name) 
                    ? this.settings.Name 
                    : PlayModeSettings.PlayModeDescription(this.settings.PlayMode);
            }
            set
            {
                this.settings.Name = value;
                this.configuration.SaveConfiguration();
                this.NotifyPropertyChanged(nameof(this.Name));
            }
        }

        [UIAction(nameof(OnResetNameClicked))]
        public void OnResetNameClicked()
        {
            this.settings.Name = String.Empty;
            this.configuration.SaveConfiguration();
            this.NotifyPropertyChanged(nameof(this.Name));
        }

        // Text Displays for the Main View
        protected string leftTrackerIcon;
        [UIValue(nameof(LeftTrackerIcon))]
        public string LeftTrackerIcon { get => this.leftTrackerIcon; set { this.leftTrackerIcon = value; this.NotifyPropertyChanged(nameof(this.LeftTrackerIcon)); } }

        protected string leftTrackerText;
        [UIValue(nameof(LeftTrackerText))]
        public string LeftTrackerText { get => this.leftTrackerText; set { this.leftTrackerText = value; this.NotifyPropertyChanged(); } }

        protected string leftTrackerHoverHint;
        [UIValue(nameof(LeftTrackerHoverHint))]
        public string LeftTrackerHoverHint { get => this.leftTrackerHoverHint; set { this.leftTrackerHoverHint = value; this.NotifyPropertyChanged(); } }

        protected string rightTrackerIcon;
        [UIValue(nameof(RightTrackerIcon))]
        public string RightTrackerIcon { get => this.rightTrackerIcon; set { this.rightTrackerIcon = value; this.NotifyPropertyChanged(nameof(this.RightTrackerIcon)); } }

        protected string rightTrackerText;
        [UIValue(nameof(RightTrackerText))]
        public string RightTrackerText { get => this.rightTrackerText; set { this.rightTrackerText = value; this.NotifyPropertyChanged(); } }

        protected string rightTrackerHoverHint;
        [UIValue(nameof(RightTrackerHoverHint))]
        public string RightTrackerHoverHint { get => this.rightTrackerHoverHint; set { this.rightTrackerHoverHint = value; this.NotifyPropertyChanged(); } }

        // Text Display for the Current Tracker in the Tracker Select Modal
        protected string currentTrackerText;

        [UIValue(nameof(CurrentTrackerText))]
        public string CurrentTrackerText { get => this.currentTrackerText; set { this.currentTrackerText = value; this.NotifyPropertyChanged(); } }

        // Events

        [UIAction(nameof(OnShowSelectLeftTracker))]
        protected void OnShowSelectLeftTracker()
        {
            if (String.IsNullOrWhiteSpace(this.settings.LeftTracker.Serial))
            {
                this.mainFlowCoordinator.ShowXRTrackerSelect(this.settings.LeftTracker);
            }
            else
            {
                this.mainFlowCoordinator.ShowVRTrackerSelect(this.settings.LeftTracker);
            }
        }

        [UIAction(nameof(OnShowSelectRightTracker))]
        protected void OnShowSelectRightTracker()
        {
            if (String.IsNullOrWhiteSpace(this.settings.RightTracker.Serial))
            {
                this.mainFlowCoordinator.ShowXRTrackerSelect(this.settings.RightTracker);
            }
            else
            {
                this.mainFlowCoordinator.ShowVRTrackerSelect(this.settings.RightTracker);
            }
        }

        [UIAction(nameof(OnClearLeftTracker))]
        protected void OnClearLeftTracker()
        {
            this.settings.LeftTracker = new TrackerConfigData();
            this.configuration.SaveConfiguration();
            this.LeftTrackerIcon = IconNames.Empty;
            this.LeftTrackerText = TrackerConfigData.NoTrackerText;
            this.LeftTrackerHoverHint = TrackerConfigData.NoTrackerHoverHint;
        }

        [UIAction(nameof(OnClearRightTracker))]
        protected void OnClearRightTracker()
        {
            this.settings.RightTracker = new TrackerConfigData();
            this.configuration.SaveConfiguration();
            this.RightTrackerIcon = IconNames.Empty;
            this.RightTrackerText = TrackerConfigData.NoTrackerText;
            this.RightTrackerHoverHint = TrackerConfigData.NoTrackerHoverHint;
        }

        /// <summary>
        /// Initializes the tracker text buttons
        /// </summary>
        private void SetTrackerText()
        {
            if (this.settings.LeftTracker.HasXRSelection())
            {
                this.LeftTrackerIcon = TrackerConfigData.MapXRDeviceTypeToIcon(this.settings.LeftTracker.OpenXRSelection);
                this.LeftTrackerText = $"XR {TrackerConfigData.MapXRDeviceTypeToName(this.settings.LeftTracker.OpenXRSelection)}";
                this.LeftTrackerHoverHint = this.settings.LeftTracker.FullName;
            }
            else if (this.settings.LeftTracker.HasVRSelection())
            {
                this.LeftTrackerIcon = this.settings.LeftTracker.Icon;
                this.LeftTrackerText = this.settings.LeftTracker.Serial;
                this.LeftTrackerHoverHint = this.settings.LeftTracker.FullName;
            }
            else
            {
                this.LeftTrackerIcon = IconNames.Empty;
                this.LeftTrackerText = TrackerConfigData.NoTrackerText;
                this.LeftTrackerHoverHint = TrackerConfigData.NoTrackerHoverHint;
            }

            if (this.settings.RightTracker.HasXRSelection())
            {
                this.RightTrackerIcon = TrackerConfigData.MapXRDeviceTypeToIcon(this.settings.RightTracker.OpenXRSelection);
                this.RightTrackerText = $"XR {TrackerConfigData.MapXRDeviceTypeToName(this.settings.RightTracker.OpenXRSelection)}";
                this.RightTrackerHoverHint = this.settings.RightTracker.FullName;
            } 
            else if (this.settings.RightTracker.HasVRSelection())
            {
                this.RightTrackerIcon = this.settings.RightTracker.Icon;
                this.RightTrackerText = this.settings.RightTracker.Serial;
                this.RightTrackerHoverHint = this.settings.RightTracker.FullName;
            }
            else
            {
                this.RightTrackerIcon = IconNames.Empty;
                this.RightTrackerText = TrackerConfigData.NoTrackerText;
                this.RightTrackerHoverHint = TrackerConfigData.NoTrackerHoverHint;
            }
        }
    }
}
