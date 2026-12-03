using AlternativePlay.Models;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.ViewControllers;
using HMUI;
using System;
using System.Linq;
using Valve.VR;
using Zenject;

namespace AlternativePlay.UI
{
    [HotReload]
    public class XRTrackerSelectView : BSMLAutomaticViewController
    {
#pragma warning disable CS0649
        [Inject]
        private Configuration configuration;
        [Inject]
        private ShowTrackersBehavior showTrackersBehavior;
        [Inject]
        private AlternativePlayMainFlowCoordinator mainFlowCoordinator;
#pragma warning restore CS0649

        // Internal tracker selection members
        private TrackerConfigData trackerConfigData;
        private TrackerConfigData originalTrackerData;

        public void SetSelectingTracker(TrackerConfigData trackerConfigData)
        {
            this.trackerConfigData = trackerConfigData;
            this.originalTrackerData = TrackerConfigData.Clone(trackerConfigData);
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);
            if (this.trackerConfigData == null)
            {
                // Calls to this method should never pass in null
                AlternativePlay.Logger.Error($"{nameof(XRTrackerSelectView)}.{nameof(DidActivate)}() Error null tracker was given at {Environment.StackTrace}");
                this.trackerConfigData = new TrackerConfigData();
            }

            this.InitializeTrackerList();
            this.showTrackersBehavior.EnableShowXRTrackers();
        }

        protected override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling)
        {
            this.showTrackersBehavior.DisableShowTrackers();
        }

        // Components
        [UIComponent(nameof(SelectTrackerList))]
        public CustomCellListTableData SelectTrackerList;

        private string currentIcon;
        [UIValue(nameof(CurrentIcon))]
        public string CurrentIcon { get => this.currentIcon; set { this.currentIcon = value; this.NotifyPropertyChanged(nameof(this.CurrentIcon)); } }

        private string currentFullName;
        [UIValue(nameof(CurrentFullName))]
        public string CurrentFullName { get => this.currentFullName; set { this.currentFullName = value; this.NotifyPropertyChanged(nameof(this.CurrentFullName)); } }

        // Events
        [UIAction(nameof(OnTrackerListCellSelected))]
        private void OnTrackerListCellSelected(TableView _, XRTrackerSelectItem tracker)
        {
            this.trackerConfigData.OpenXRSelection = tracker.Selection;
            this.trackerConfigData.Icon = tracker.Icon;
            this.trackerConfigData.Serial = null;
            this.trackerConfigData.FullName = tracker.FullName;

            this.CurrentIcon = tracker.Icon;
            this.CurrentFullName = tracker.FullName;

            this.showTrackersBehavior.SetSelectedTracker(this.trackerConfigData);
        }

        [UIAction(nameof(OnSelected))]
        private void OnSelected()
        {
            this.configuration.SaveConfiguration();
            this.mainFlowCoordinator.DismissTrackerSelect();
        }

        [UIAction(nameof(OnCancelled))]
        private void OnCancelled()
        {
            TrackerConfigData.Copy(this.originalTrackerData, this.trackerConfigData);
            this.configuration.SaveConfiguration();
            this.mainFlowCoordinator.DismissTrackerSelect();
        }

        [UIAction(nameof(SwitchToOpenVR))]
        private void SwitchToOpenVR()
        {
            TrackerConfigData.Copy(this.originalTrackerData, this.trackerConfigData);
            this.mainFlowCoordinator.ShowVRTrackerSelect(this.trackerConfigData);
        }

        /// <summary>
        /// Initializes the state and the bound variables for the Tracker Select list
        /// </summary>
        private void InitializeTrackerList()
        {
            // Set the currently used tracker text
            this.CurrentIcon = String.IsNullOrWhiteSpace(this.trackerConfigData.Icon) ? IconNames.Empty : this.trackerConfigData.Icon;
            this.CurrentFullName = String.IsNullOrWhiteSpace(this.trackerConfigData.FullName) ? TrackerConfigData.NoTrackerHoverHint : this.trackerConfigData.FullName;

            // Load the list of XR device selections
            var xrSelectionList = Enum.GetValues(typeof(OpenXRSelection)).Cast<OpenXRSelection>().Skip(1).ToList();
            var list = xrSelectionList.Select(value => new XRTrackerSelectItem
            {
                Icon = TrackerConfigData.MapXRDeviceTypeToIcon(value),
                Selection = value,
                FullName = $"XR {TrackerConfigData.MapXRDeviceTypeToName(value)}",
            }).ToList();

            this.SelectTrackerList.TableView.ClearSelection();
            this.SelectTrackerList.Data.Clear();
            this.SelectTrackerList.Data = list.Cast<object>().ToList();
            this.SelectTrackerList.TableView.ReloadData();

            // Select the item in the list
            this.SelectTrackerList.TableView.SelectCellWithIdx((int)this.trackerConfigData.OpenXRSelection);

            // Set the Tracker Renderer to show trackers
            this.showTrackersBehavior.SetSelectedTracker(this.trackerConfigData);
        }
    }

    public class XRTrackerSelectItem
    {
        [UIValue(nameof(Icon))]
        public string Icon { get; set; }

        [UIValue(nameof(FullName))]
        public string FullName { get; set; }

        public OpenXRSelection Selection { get; set; }

    }
}

