using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using HomeSeer.Jui.Views;
using HomeSeer.PluginSdk.Devices;
using HomeSeer.PluginSdk.Events;
using HomeSeer.PluginSdk.Logging;
using HSPI_WX200MultiStatus.DataStructures;
using HSPI_WX200MultiStatus.Enums;

namespace HSPI_WX200MultiStatus {
	public class GroupModificationAction : AbstractActionType {
		private IGetDevicesActionListener Listener => ActionListener as IGetDevicesActionListener;
		
		private string InputIdDeviceSelect => $"{PageId}_Device";
		private string InputIdDeviceCountLabel => $"{PageId}_DeviceCount";
		private string InputIdDeviceUnsupportingCountLabel => $"{PageId}_UnsupportingDeviceCount";
		private string InputIdModificationAction => $"{PageId}_ModificationAction";
		private string InputIdGroupName => $"{PageId}_GroupName";
		private string InputIdGroupNameDropDown => $"{PageId}_GroupName_dropdown";

		public GroupModificationAction() { }

		public GroupModificationAction(int id, int eventRef, byte[] dataIn, ActionTypeCollection.IActionTypeListener listener, bool logDebug = false)
			: base(id, eventRef, dataIn, listener, logDebug) { }

		protected override string GetName() {
			return "HS-WX200+ Status: Status Group Modification";
		}

		protected override void OnNewAction() {
			ConfigPage = _initNewConfigPage().Page;
		}

		public override bool IsFullyConfigured() {
			return !string.IsNullOrEmpty(_getFieldValue(InputIdDeviceSelect))
				   && !string.IsNullOrEmpty(_getFieldValue(InputIdModificationAction))
				   && !string.IsNullOrEmpty(_getSelectedGroupName(InputIdGroupName));
		}

		protected override bool OnConfigItemUpdate(AbstractView configViewChange) {
			// Update the selection in our config page so that _getFieldValue will work in our factory methods
			ConfigPage.UpdateViewById(configViewChange);
						
			// Initialize
			Listener.WriteLog(ELogType.Debug, "OnConfigItemUpdate: ID of the updated item is: " + configViewChange.Id);
			bool shouldUpdateView = false;


			// If we changed the Group Name text field, set the dropdown to the default entry
			if (configViewChange.Id == InputIdGroupName) {
				if (((InputView)ConfigPage.GetViewById(InputIdGroupName)).GetStringValue() != "")
				{
					((SelectListView)ConfigPage.GetViewById(InputIdGroupNameDropDown)).UpdateValue("-1");
					ConfigPage.UpdateViewValueById(InputIdGroupNameDropDown, "-1");
                    Listener.WriteLog(ELogType.Debug, "OnConfigItemUpdate: Updating Group Name dropdown field to -1");
                    shouldUpdateView = true;
				}
			} else if (configViewChange.Id == InputIdGroupNameDropDown)

			// If we changed the Group Name dropdown, set the text field to blank
			{
				if (((SelectListView)ConfigPage.GetViewById(InputIdGroupNameDropDown)).GetSelectedOptionKey() != "_none")
				{
					ConfigPage.GetViewById(InputIdGroupName).UpdateValue("");
                    Listener.WriteLog(ELogType.Debug, "OnConfigItemUpdate: Updating Group Name text field to blank");
                    shouldUpdateView = true;
				}
			} else if (configViewChange.Id == InputIdDeviceSelect)

			// If we are done with Device selection, proceed to the ModificationAction section
			{
				ConfigPage = _initConfigPageWithModificationAction().Page;
			} else if (configViewChange.Id == InputIdModificationAction)

			// If we are done with the ModificationAction selection, proceed to the Group Name section
			{ 
                    ConfigPage = _initConfigPageWithGroupTarget().Page;
            }

			// We can return false here since we already did ConfigPage.UpdateViewById, which is all returning true here does
			return shouldUpdateView;
		}

		public override string GetPrettyString() {
			// Initialize
			StringBuilder builder = new StringBuilder();

			// Output which device
			string deviceName = _getFieldDisplayValue(InputIdDeviceSelect);
            builder.Append( $"Modify HS-W200+ group membership for '{deviceName}'");

			// Output the action
			builder.Append(" by ");
			builder.Append((_getFieldDisplayValue(InputIdModificationAction) == "Remove") ? "removing" : "adding");
			Listener.WriteLog(ELogType.Info, "Group modification Action value as retrieved during GetPrettyString(): " + _getFieldDisplayValue(InputIdModificationAction));

			// Output the group name 
			//string groupName = (_getFieldDisplayValue(InputIdGroupName) != "") ? _getFieldDisplayValue(InputIdGroupName) : _getFieldDisplayValue(InputIdGroupNameDropDown);
			string groupName = _getSelectedGroupName(InputIdGroupName);
            builder.Append(" group: ");
			builder.Append(groupName);

			// Return
			string finalStr = builder.ToString();
			Listener.WriteLog(ELogType.Debug, "Pretty string for action: " + finalStr);
			return finalStr;
        }

        public override bool OnRunAction() {

			foreach (var device in _getDeviceCollection())
			{
				// Gather information
				WX200GroupModificationAction modificationAction = _getFieldValue(InputIdModificationAction) == "0" ? WX200GroupModificationAction.Remove : WX200GroupModificationAction.Add;
				//string groupName = _getFieldValue(InputIdGroupName);
				string groupName = _getSelectedGroupName(InputIdGroupName);

                // Execute group change
                Listener.ModifyDeviceGroupMembership(device.DevRef, groupName, modificationAction);
			}
            
			return true;
		}

		public override bool ReferencesDeviceOrFeature(int devOrFeatRef) {
			return _getDeviceCollection().ContainsDevice(devOrFeatRef);
		}

		private int _getFieldSelection(string fieldId) {
			return !ConfigPage.ContainsViewWithId(fieldId) ? -1 : ((SelectListView) ConfigPage.GetViewById(fieldId)).Selection;
		}

		private string _getFieldValue(string fieldId) {
            Listener.WriteLog(ELogType.Debug, "_getFieldValue requested for fieldId: " + fieldId);

            // If the view doesn't contain this fieldId, return an empty string
            if (!ConfigPage.ContainsViewWithId(fieldId)) { return ""; }

			// Otherwise, return the value from the ConfigPage View
			switch (ConfigPage.GetViewById(fieldId).Type)
			{
				case HomeSeer.Jui.Types.EViewType.SelectList:
					return ((SelectListView)ConfigPage.GetViewById(fieldId)).GetSelectedOptionKey();
					break;

				case HomeSeer.Jui.Types.EViewType.Input:
                    return ((InputView)ConfigPage.GetViewById(fieldId)).Value;
					break;

				default:
					return null;

            }
			//return !ConfigPage.ContainsViewWithId(fieldId) ? "" : ((SelectListView) ConfigPage.GetViewById(fieldId)).GetSelectedOptionKey();
		}
		
		private string _getFieldDisplayValue(string fieldId) {
			Listener.WriteLog(ELogType.Debug, "_getFieldDisplayValue requested for fieldId: " + fieldId);

            // If the view doesn't contain this fieldId, return an empty string
            if (!ConfigPage.ContainsViewWithId(fieldId)) { return ""; }

            // Otherwise, return the value from the ConfigPage View
            switch (ConfigPage.GetViewById(fieldId).Type)
            {
                case HomeSeer.Jui.Types.EViewType.SelectList:
                    return ((SelectListView)ConfigPage.GetViewById(fieldId)).GetSelectedOption();
                    break;

                case HomeSeer.Jui.Types.EViewType.Input:
                    return ((InputView)ConfigPage.GetViewById(fieldId)).Value;
                    break;

                default:
                    return null;

            }
			//return !ConfigPage.ContainsViewWithId(fieldId) ? "" : ((SelectListView) ConfigPage.GetViewById(fieldId)).GetSelectedOption();
		}

		private DeviceCollection _getDeviceCollection() {
			return Listener.GetDeviceCollection(_getFieldValue(InputIdDeviceSelect));
		}

		private PageFactory _initNewConfigPage() {
			List<string> deviceListOptions = new List<string> {"(All)"};
			List<string> deviceListOptionsKeys = new List<string> {"__all"};


			Dictionary<string, WX200Device> deviceList = Listener.GetDevices();
			List<string> deviceNames = new List<string>(deviceList.Keys);
			deviceNames.Sort();

			foreach (string deviceName in deviceNames) {
				deviceListOptions.Add(deviceName);
				deviceListOptionsKeys.Add(deviceList[deviceName].DevRef.ToString());
			}
			
			return PageFactory.CreateEventActionPage(PageId, "Action")
				.WithDropDownSelectList(InputIdDeviceSelect, "Device", deviceListOptions, deviceListOptionsKeys, _getFieldSelection(InputIdDeviceSelect));
		}

		private PageFactory _initConfigPageWithModificationAction() {
			List<string> groupModificationActionOptions = new List<string> {"Add", "Remove"};
			List<string> groupModificationActionOptionsKeys = new List<string> {"1", "0"};

            return _initNewConfigPage()
                .WithDropDownSelectList(InputIdModificationAction, "Add or Remove from group", groupModificationActionOptions, groupModificationActionOptionsKeys, _getFieldSelection(InputIdModificationAction));
		}

        private PageFactory _initConfigPageWithGroupTarget()
        {
			// Build list of existing groups
			List<string> existingGroupNames = new List<string> { "(See text field)" };
			List<string> existingGroupKeys = new List<string> { "_none" };

			// Get existing groups and add them to our lists
			foreach (string groupName in Listener.GetDeviceGroups())
			{
				existingGroupNames.Add( groupName);
				existingGroupKeys.Add( "_" + groupName );
			}

			// Build the text box and drop down views
			InputView inputGroupNameView = new InputView(InputIdGroupName, "Group name (freeform)", HomeSeer.Jui.Types.EInputType.Text);
			SelectListView inputGroupDropdown = new SelectListView(InputIdGroupNameDropDown, "Group name", existingGroupNames, existingGroupKeys);
			
			// Build the ViewGroup
			ViewGroup inputViewGroup = new ViewGroup(InputIdGroupName + "_group", "Group name - either type in a name or select from the drop-down");
			inputViewGroup.AddView(inputGroupDropdown);
            inputViewGroup.AddView(inputGroupNameView);

            return _initConfigPageWithModificationAction()
				.WithView(inputViewGroup);
				//.WithInput(InputIdGroupName, "Group name", HomeSeer.Jui.Types.EInputType.Text);
        }

        private string _getSelectedGroupName(string fieldId)
        {
            // Initialize
            Listener.WriteLog(ELogType.Debug, "_getFieldValue requested for fieldId: " + fieldId);
			string groupNameKey = "";
			string groupNameValue = "";

			// Get the Group Name from the drop-down list, unless the default item is selected
			if (ConfigPage.ContainsViewWithId(InputIdGroupNameDropDown))
			{
				groupNameKey = ((SelectListView)ConfigPage.GetViewById(InputIdGroupNameDropDown)).GetSelectedOptionKey();
				groupNameValue = ((SelectListView)ConfigPage.GetViewById(InputIdGroupNameDropDown)).GetSelectedOption();
				if (groupNameKey != "_none" && groupNameKey != "")
				{
					Listener.WriteLog(ELogType.Debug, "_getFieldValue requested for fieldId: " + fieldId + " - value is: " + groupNameValue);
					return groupNameValue;
				}
			}

            // If this is the default option, then we need to check the text field (if it exists)
			if ( ConfigPage.ContainsViewWithId(fieldId) ) {
				groupNameValue = ((InputView)ConfigPage.GetViewById(fieldId)).GetStringValue();
			} else
			{
				groupNameValue = "";
			}

			// We can return this value. If nothing was entered, we'll get an empty string anyway and that's ok
			Listener.WriteLog(ELogType.Debug, "_getFieldValue requested for fieldId: " + fieldId + " - value is: " + groupNameValue);
			return groupNameValue;
    
        }


    }

}
