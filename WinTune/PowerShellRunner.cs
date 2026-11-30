using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace WinTune
{
    internal sealed class PowerShellResult
    {
        public int ExitCode { get; set; }
        public string Output { get; set; }
    }

    internal static class PowerShellRunner
    {
        public static async Task<PowerShellResult> RunAsync(string command)
        {
            string id = Guid.NewGuid().ToString("N");
            string outputPath = Path.Combine(Path.GetTempPath(), "WinTune-" + id + ".log");
            string expectedSid;
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                if (identity.User == null)
                {
                    throw new InvalidOperationException("The current Windows account could not be identified.");
                }
                expectedSid = identity.User.Value;
            }

            string encodedScript = Convert.ToBase64String(Encoding.Unicode.GetBytes(BuildScript(command, outputPath, expectedSid)));

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encodedScript,
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        throw new InvalidOperationException("PowerShell could not be started.");
                    }

                    await Task.Run(() => process.WaitForExit());
                    if (process.ExitCode == 23)
                    {
                        throw new InvalidOperationException("Elevation used a different Windows account. No changes were made. Run WinTune under the administrator account you intend to change.");
                    }

                    return new PowerShellResult
                    {
                        ExitCode = process.ExitCode,
                        Output = File.Exists(outputPath) ? File.ReadAllText(outputPath, Encoding.UTF8).Trim() : String.Empty
                    };
                }
            }
            finally
            {
                TryDelete(outputPath);
            }
        }

        private static string BuildScript(string command, string outputPath, string expectedSid)
        {
            string escapedOutputPath = EscapePowerShellString(outputPath);
            string escapedExpectedSid = EscapePowerShellString(expectedSid);
            return "$expectedSid = '" + escapedExpectedSid + "'\r\n" +
                   "$currentSid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User.Value\r\n" +
                   "if ($currentSid -ne $expectedSid) { exit 23 }\r\n" +
                   "$ErrorActionPreference = 'Stop'\r\n" +
                   "$global:WinTuneOperationFailed = $false\r\n" +
                   "try {\r\n" +
                   "  $captured = & {\r\n" + command + "\r\n  } *>&1\r\n" +
                   "  $lines = @($captured | ForEach-Object { $_.ToString() })\r\n" +
                   "  [System.IO.File]::WriteAllText('" + escapedOutputPath + "', [string]::Join([Environment]::NewLine, $lines), [System.Text.Encoding]::UTF8)\r\n" +
                   "  if ($global:WinTuneOperationFailed) { exit 1 }\r\n" +
                   "  exit 0\r\n" +
                   "} catch {\r\n" +
                   "  [System.IO.File]::WriteAllText('" + escapedOutputPath + "', $_.ToString(), [System.Text.Encoding]::UTF8)\r\n" +
                   "  exit 1\r\n" +
                   "}\r\n";
        }

        private static string EscapePowerShellString(string value)
        {
            return value.Replace("'", "''");
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
