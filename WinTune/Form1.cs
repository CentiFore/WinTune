using System;
using System.Drawing;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinTune
{
    public partial class Form1 : Form
    {
        private RichTextBox txtLog;
        private Label lblStatus;
        private bool isWorking;

        public Form1()
        {
            BuildModernUI();
            FormClosing += Form1_FormClosing;
        }

        private void BuildModernUI()
        {
            this.Text = "WinTune Optimizer Pro";
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            this.Size = new Size(850, 600);
            this.BackColor = Color.FromArgb(18, 18, 20);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 10F);
            this.StartPosition = FormStartPosition.CenterScreen;

            Panel pnlMain = new Panel();
            pnlMain.Dock = DockStyle.Fill;
            pnlMain.Padding = new Padding(40, 40, 40, 150);

            Panel pnlSidebar = new Panel();
            pnlSidebar.BackColor = Color.FromArgb(24, 24, 28);
            pnlSidebar.Dock = DockStyle.Left;
            pnlSidebar.Width = 220;

            this.Controls.Add(pnlMain);
            this.Controls.Add(pnlSidebar);

            Label lblLogo = new Label();
            lblLogo.Text = "⚡ WinTune";
            lblLogo.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lblLogo.ForeColor = Color.FromArgb(0, 230, 118);
            lblLogo.Location = new Point(20, 30);
            lblLogo.AutoSize = true;
            pnlSidebar.Controls.Add(lblLogo);

            Button btnRestore = new Button();
            btnRestore.Text = "  ↩️ Restore Saved Settings";
            btnRestore.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnRestore.ForeColor = Color.FromArgb(255, 100, 100);
            btnRestore.BackColor = Color.Transparent;
            btnRestore.FlatStyle = FlatStyle.Flat;
            btnRestore.FlatAppearance.BorderSize = 0;
            btnRestore.TextAlign = ContentAlignment.MiddleLeft;
            btnRestore.Location = new Point(10, 450);
            btnRestore.Size = new Size(200, 40);
            btnRestore.Cursor = Cursors.Hand;
            btnRestore.Click += BtnRestore_Click;
            pnlSidebar.Controls.Add(btnRestore);

            Button btnHelp = new Button();
            btnHelp.Text = "  ❓ How to Use";
            btnHelp.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnHelp.ForeColor = Color.FromArgb(139, 92, 246);
            btnHelp.BackColor = Color.Transparent;
            btnHelp.FlatStyle = FlatStyle.Flat;
            btnHelp.Location = new Point(10, 500);
            btnHelp.Size = new Size(200, 40);
            btnHelp.Click += (s, e) => MessageBox.Show("1. Review and confirm each action.\n2. Use the same Windows account when approving UAC; alternate credentials are rejected.\n3. Some changes require a PC restart.", "How to Use");
            pnlSidebar.Controls.Add(btnHelp);

            Label lblTitle = new Label();
            lblTitle.Text = "System Dashboard";
            lblTitle.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(40, 40);
            pnlMain.Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "One-click solutions to clean, optimize, and protect your Windows.";
            lblSubtitle.Font = new Font("Segoe UI", 11F);
            lblSubtitle.ForeColor = Color.FromArgb(160, 160, 170);
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(45, 90);
            pnlMain.Controls.Add(lblSubtitle);

            CreateActionButton(pnlMain, "🛡️ Privacy Protection", "Change selected ads, diagnostic-data, and Copilot policies.", 140, BtnPrivacy_Click);
            CreateActionButton(pnlMain, "🧹 Bloatware Cleaner", "Remove unnecessary built-in Windows apps.", 230, BtnBloatware_Click);
            CreateActionButton(pnlMain, "🚀 System Tweaks", "Experimental Windows 11 taskbar and context-menu tweaks.", 320, BtnTweaks_Click);

            lblStatus = new Label();
            lblStatus.Text = "Ready.";
            lblStatus.ForeColor = Color.Gray;
            lblStatus.Location = new Point(45, 410);
            lblStatus.AutoSize = true;
            pnlMain.Controls.Add(lblStatus);

            txtLog = new RichTextBox();
            txtLog.Location = new Point(45, 440);
            txtLog.Size = new Size(480, 80);
            txtLog.BackColor = Color.FromArgb(10, 10, 12);
            txtLog.ForeColor = Color.FromArgb(0, 230, 118);
            txtLog.Font = new Font("Consolas", 9F);
            txtLog.ReadOnly = true;
            txtLog.Text = "> System ready...";
            pnlMain.Controls.Add(txtLog);
        }

        private void CreateActionButton(Panel parent, string title, string desc, int yPos, EventHandler onClick)
        {
            Button btn = new Button();
            btn.Location = new Point(45, yPos);
            btn.Size = new Size(480, 70);
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = Color.FromArgb(30, 30, 35);
            btn.ForeColor = Color.White;
            btn.FlatAppearance.BorderColor = Color.FromArgb(50, 50, 55);
            btn.TextAlign = ContentAlignment.MiddleLeft;
            btn.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btn.Text = "  " + title + "\n  " + desc;
            btn.Click += onClick;
            parent.Controls.Add(btn);
        }

        private async void BtnPrivacy_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Disable Ads, Telemetry and Copilot?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.No) return;
            string contentDelivery = @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
            string dataCollection = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection";
            string copilot = @"HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot";
            string script =
                "New-Item -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager' -Force | Out-Null; " +
                "Set-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager' -Name 'SubscribedContent-338388Enabled' -Value 0; " +
                "New-Item -Path 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection' -Force | Out-Null; " +
                "Set-ItemProperty -Path 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection' -Name 'AllowTelemetry' -Value 0 -Type DWord; " +
                "New-Item -Path 'HKCU:\\Software\\Policies\\Microsoft\\Windows\\WindowsCopilot' -Force | Out-Null; " +
                "Set-ItemProperty -Path 'HKCU:\\Software\\Policies\\Microsoft\\Windows\\WindowsCopilot' -Name 'TurnOffWindowsCopilot' -Value 1 -Type DWord";
            await ExecuteActionAsync(script, "Privacy settings updated!",
                new[]
                {
                    new RegistryTarget(contentDelivery, "SubscribedContent-338388Enabled"),
                    new RegistryTarget(dataCollection, "AllowTelemetry"),
                    new RegistryTarget(copilot, "TurnOffWindowsCopilot")
                });
        }

        private async void BtnBloatware_Click(object sender, EventArgs e)
        {
            string warning = "This removes matching Xbox, Skype, Office Hub, Zune and Maps apps for this user.\nWindows does not provide a reliable automatic undo for app removal.\n\nContinue?";
            if (MessageBox.Show(warning, "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.No) return;
            string script =
                "$failures = @(); $matched = 0; " +
                "foreach ($pattern in @('*xbox*', '*skype*', '*officehub*', '*zune*', '*maps*')) { " +
                "try { $packages = @(Get-AppxPackage -Name $pattern -ErrorAction Stop) } " +
                "catch { $failures += ('Could not list ' + $pattern + ': ' + $_.Exception.Message); continue }; " +
                "foreach ($package in $packages) { $matched++; " +
                "try { Write-Output ('Removing ' + $package.Name); " +
                "Remove-AppxPackage -Package $package.PackageFullName -Confirm:$false -ErrorAction Stop; " +
                "Write-Output ('Removed ' + $package.Name) } " +
                "catch { $failures += ('Could not remove ' + $package.Name + ': ' + $_.Exception.Message) } } }; " +
                "if ($matched -eq 0) { Write-Output 'No matching packages found.' }; " +
                "if ($failures.Count -gt 0) { $global:WinTuneOperationFailed = $true; " +
                "$failures | ForEach-Object { Write-Output ('ERROR: ' + $_) } }";
            await ExecuteActionAsync(script, "App removal operation completed. See the log for package results.", null);
        }

        private async void BtnTweaks_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Apply the experimental Windows 11 taskbar and classic-context-menu registry tweaks? The context-menu override is undocumented and may not work on every Windows 11 build.", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.No) return;

            bool isWindows11;
            try
            {
                isWindows11 = IsWindows11Client();
            }
            catch (Exception ex)
            {
                AppendLog("> ERROR: " + ex.Message);
                MessageBox.Show(ex.Message, "Unsupported Windows version", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!isWindows11)
            {
                MessageBox.Show("Windows 10 already uses a left-aligned taskbar and the classic context menu. No changes were made.", "No tweak needed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string taskbar = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            string clsid = @"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
            string inproc = clsid + @"\InprocServer32";
            string script =
                "New-Item -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced' -Force | Out-Null; " +
                "Set-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced' -Name 'TaskbarAl' -Value 0; " +
                "New-Item -Path 'HKCU:\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32' -Force | Out-Null; " +
                "Set-ItemProperty -Path 'HKCU:\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32' -Name '(default)' -Value ''";
            await ExecuteActionAsync(script, "System tweaks applied. Restart Windows Explorer or the PC.",
                new[]
                {
                    new RegistryTarget(taskbar, "TaskbarAl"),
                    new RegistryTarget(clsid, null),
                    new RegistryTarget(inproc, "(default)")
                });
        }

        private async void BtnRestore_Click(object sender, EventArgs e)
        {
            if (!RegistryBackup.HasSnapshot)
            {
                MessageBox.Show("No saved registry state was found. WinTune can only restore settings it changed after this version was installed. Removed apps cannot be restored here.", "Nothing to restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string warning = "This restores registry settings to the values saved before WinTune first changed them.\nRemoved apps cannot be restored.\n\nContinue?";
            if (MessageBox.Show(warning, "Restore Saved Settings", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.No) return;

            string restoreScript;
            try
            {
                restoreScript = RegistryBackup.BuildRestoreScript();
            }
            catch (Exception ex)
            {
                AppendLog("> ERROR: " + ex.Message);
                MessageBox.Show(ex.Message, "Restore could not be prepared", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await ExecuteActionAsync(restoreScript,
                "Saved registry settings were restored.", null, clearSnapshotOnSuccess: true);
        }

        private async Task ExecuteActionAsync(string script, string successMessage, RegistryTarget[] targets, bool clearSnapshotOnSuccess = false)
        {
            if (isWorking) return;

            isWorking = true;
            try
            {
                lblStatus.Text = "Working...";
                AppendLog("> Starting elevated operation...");
                UseWaitCursor = true;
                SetActionControlsEnabled(false);

                if (targets != null)
                {
                    RegistryBackup.SaveBeforeChange(targets);
                }

                PowerShellResult result = await PowerShellRunner.RunAsync(script);
                if (!String.IsNullOrWhiteSpace(result.Output))
                {
                    AppendLog(result.Output);
                }

                if (result.ExitCode != 0)
                {
                    throw new InvalidOperationException("PowerShell exited with code " + result.ExitCode + ".");
                }

                if (clearSnapshotOnSuccess)
                {
                    RegistryBackup.ClearSnapshot();
                }

                AppendLog("> SUCCESS: " + successMessage);
                lblStatus.Text = "Ready.";
                MessageBox.Show(successMessage, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("> ERROR: " + ex.Message);
                lblStatus.Text = "Error.";
                string message = ex.Message;
                if (targets != null && RegistryBackup.HasSnapshot)
                {
                    message += "\n\nA registry backup remains. If some settings changed before the error, use Restore Saved Settings to revert them.";
                }
                MessageBox.Show(message, "Operation failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isWorking = false;
                UseWaitCursor = false;
                SetActionControlsEnabled(true);
            }
        }

        private void SetActionControlsEnabled(bool enabled)
        {
            foreach (Control control in Controls)
            {
                SetChildControlsEnabled(control, enabled);
            }
        }

        private void SetChildControlsEnabled(Control parent, bool enabled)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is Button)
                {
                    child.Enabled = enabled;
                }
                SetChildControlsEnabled(child, enabled);
            }
        }

        private void AppendLog(string text)
        {
            txtLog.AppendText(Environment.NewLine + text.TrimEnd());
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.ScrollToCaret();
        }

        private static bool IsWindows11Client()
        {
            using (RegistryKey localMachine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default))
            using (RegistryKey currentVersion = localMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false))
            {
                if (currentVersion == null)
                {
                    throw new InvalidOperationException("Could not determine the Windows version.");
                }

                string productName = Convert.ToString(currentVersion.GetValue("ProductName"));
                string buildText = Convert.ToString(currentVersion.GetValue("CurrentBuildNumber"));
                int build;
                if (!Int32.TryParse(buildText, out build) ||
                    String.IsNullOrEmpty(productName) ||
                    productName.IndexOf("Server", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    throw new InvalidOperationException("This tweak supports Windows 10 and Windows 11 client editions only.");
                }

                if (build >= 22000)
                {
                    return true;
                }

                if (build >= 10240)
                {
                    return false;
                }

                throw new InvalidOperationException("This tweak supports Windows 10 and Windows 11 only.");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (isWorking)
            {
                e.Cancel = true;
                MessageBox.Show("Wait for the current system operation to finish before closing WinTune.", "Operation in progress", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}