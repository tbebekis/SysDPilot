# SysDPilot

SysDPilot is an open-source Linux desktop app for inspecting and managing systemd services.

## Installation

The self-contained package is for Linux x64 desktops running systemd. It includes the .NET runtime.

1. Download the Linux x64 `.tar.gz` archive from [GitHub Releases](https://github.com/tbebekis/SysDPilot/releases).
2. Extract the archive into a folder.
3. Open the folder and double-click `SysDPilot`, or run `./SysDPilot` from a terminal in that folder.


![SysDPilot](SysDPilot.jpg)

## Service scopes

- **System** shows machine-wide services, such as `NetworkManager.service`.
- **User** shows services managed by systemd for the account running SysDPilot, such as `dconf.service` on some desktops.

SysDPilot asks the selected systemd manager for its service list through `systemctl`. It reads both loaded units and installed unit files. The total in the status bar counts each service name once.

## Reading the list

- **Runtime** shows the current state reported by systemd, such as `active`, `inactive`, or `failed`. A dash means the service file was found but the unit was absent from the loaded units list.
- **Enablement** shows the unit file state, such as `enabled`, `disabled`, `static`, or `masked`. A service can be active even when disabled. A dash means no matching unit file state was reported.
- **Description** comes from the loaded unit and can be blank for entries found only in the unit files list.

You may see `generated` entries in **User**, including some `app-…@autostart.service` units. Systemd can generate these from desktop autostart entries.

If a list fails to load, check the **Activity log** for the error reported by `systemctl`.

See the [systemctl manual](https://www.freedesktop.org/software/systemd/man/latest/systemctl.html) for details on the two lists and unit file states.

## Service actions

Select a service to use the action buttons above the list. Hover over a button to see its name.

- **Start**, **Stop**, and **Restart** change the running service. Stop and Restart ask for confirmation.
- **Enable** and **Disable** change automatic activation settings. The running state is managed separately.

System actions may require authorization through polkit. SysDPilot reloads the list after an action and records the result in the activity log.

If an action fails, expand **Service log** in the error dialog to see recent journal entries for that service, when available.

## Credits

SysDPilot's desktop interface is built with [Avalonia UI](https://avaloniaui.net/).
