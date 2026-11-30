# WinTune Optimizer Pro

A Windows optimization tool built with C# and WinForms.
![WinTune](main.png)
## Current implementation (not yet verified on Windows)
- **Privacy settings:** The code attempts to change selected advertising, telemetry, and Copilot registry values.
- **Built-in app removal:** The code attempts to remove matching Xbox, Skype, Office Hub, Zune, and Maps packages for the current user.
- **System tweaks:** The code attempts left taskbar alignment and the classic context-menu override on Windows 11 only.
- **Restore saved settings:** The code saves selected registry values before changing them and attempts to restore their saved state.
- **Operation log:** The code captures output and exit status from the elevated PowerShell process.

The project targets .NET Framework 4.7.2. Debug and Release compilation succeeded against the 4.7.2 reference assemblies; Windows 10/11 runtime behavior has not been verified.

## 🚀 How to Use
1. Download a release build for Windows.
2. Select an action and review its confirmation before proceeding.
3. Approve the Windows elevation prompt using the same Windows account. WinTune rejects elevation with different credentials so it cannot change another account's HKCU settings.
4. Restart Windows Explorer or the PC if a taskbar or context menu change does not take effect.

## Important limitations
- Registry changes are backed up in `%LOCALAPPDATA%\WinTune\registry-snapshot.xml` before they are first applied. Restore uses that saved state; it does not guess Windows defaults. The snapshot is removed after a successful restore.
- Restore returns the recorded pre-WinTune values and will overwrite later changes to those same registry values.
- Restore removes keys created by WinTune only when they are empty; keys containing other values are preserved to avoid deleting unrelated settings.
- Removing Appx packages is not included in registry restore. Windows may require reinstalling removed apps separately.
- The taskbar/context-menu tweak is Windows 11-only. The classic-context-menu registry override is undocumented and may stop working on some Windows 11 builds. Windows 10 already has a left-aligned taskbar and classic context menu, so this action makes no changes there.
- Windows editions, versions, and organization policies can affect whether a setting is supported or takes effect. In particular, setting the telemetry policy value does not guarantee that diagnostic data is disabled.
- Elevated operations are rejected if UAC switches to a different Windows account, preventing HKCU changes from being applied to the wrong profile.
- Back up important data and create a Windows restore point before changing system settings. Review the source before running software that requests administrator access.

## Windows manual test plan

These steps have **not** been run in this Linux environment. Use a disposable Windows 10/11 virtual machine or a test PC with a restore point; do not validate destructive actions on a production machine.

1. Install Visual Studio's .NET desktop development workload and the .NET Framework 4.7.2 Developer Pack. Open `WinTune.sln`, select Release, and build. Confirm the build completes and launches.
2. On each Windows version, record the current values for `SubscribedContent-338388Enabled`, `AllowTelemetry`, `TurnOffWindowsCopilot`, `TaskbarAl`, and the default value under the WinTune CLSID `InprocServer32` key. A `reg query` error for a value/key means it was absent. Also record the matching Appx packages for the test user:

   ```bat
   reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager" /v SubscribedContent-338388Enabled
   reg query "HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection" /v AllowTelemetry
   reg query "HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot" /v TurnOffWindowsCopilot
   reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced" /v TaskbarAl
   reg query "HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32" /ve
   powershell -NoProfile -Command "Get-AppxPackage | Where-Object { $_.Name -match 'xbox|skype|officehub|zune|maps' } | Select-Object Name, PackageFullName"
   ```
3. On a clean VM with no previous WinTune snapshot, click each action and choose **No**. Confirm that no registry values or packages change and that no registry snapshot is created.
4. Choose **Yes** for a registry action, then cancel the UAC prompt. Confirm that the action is reported as failed and no settings changed. A snapshot may remain because it is saved before UAC; this is safe to restore.
5. On Windows 10, confirm the taskbar/context-menu action reports that no changes are needed. Confirm registry values remain unchanged.
6. On Windows 11, approve the experimental tweak. Check that `TaskbarAl` is `0` and the CLSID `InprocServer32` default value is an empty string. Restart Windows Explorer and verify the actual taskbar and context-menu behavior; registry values alone do not prove the tweak works on that build.
7. Approve Privacy Protection and compare the registry values with the recorded baseline. Verify the operation log and remember that Windows edition or organization policy can override the telemetry setting.
8. In the disposable VM, choose **No** for app removal and confirm packages remain. Repeat with **Yes** and check the per-package log and the current user's installed packages. Confirm no other user's packages were removed; app removal has no automatic undo.
9. Choose **Restore Saved Settings**, confirm, and verify each registry value returns to its recorded original value. Values that were absent before should be absent again, unrelated registry values should remain, and the snapshot should be removed only after a successful restore.
10. If available, test from a standard account and enter credentials for a different administrator at UAC. Confirm WinTune refuses the operation and does not change either account's registry settings.

## License
MIT License.
