using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace WinTune
{
    internal sealed class RegistryTarget
    {
        public RegistryTarget(string keyPath, string valueName)
        {
            KeyPath = keyPath;
            ValueName = valueName;
        }

        public string KeyPath { get; private set; }
        public string ValueName { get; private set; }
    }

    [XmlRoot("RegistrySnapshot")]
    public sealed class RegistrySnapshot
    {
        [XmlElement("Entry")]
        public List<RegistryEntry> Entries { get; set; }

        public RegistrySnapshot()
        {
            Entries = new List<RegistryEntry>();
        }
    }

    public sealed class RegistryEntry
    {
        public string KeyPath { get; set; }
        public string ValueName { get; set; }
        public bool IsKeyOnly { get; set; }
        public bool KeyExisted { get; set; }
        public bool ValueExisted { get; set; }
        public string ValueKind { get; set; }
        public string ValueData { get; set; }
    }

    internal static class RegistryBackup
    {
        private static readonly string[] SupportedKeyRoots =
        {
            @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
            @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection",
            @"HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot",
            @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
            @"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}",
            @"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"
        };

        private static readonly string SnapshotPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinTune",
            "registry-snapshot.xml");

        public static bool HasSnapshot
        {
            get { return File.Exists(SnapshotPath); }
        }

        public static void SaveBeforeChange(IEnumerable<RegistryTarget> targets)
        {
            RegistrySnapshot snapshot = LoadSnapshot();
            ValidateSnapshot(snapshot);
            var known = new HashSet<string>(snapshot.Entries.Select(GetEntryId), StringComparer.OrdinalIgnoreCase);

            foreach (RegistryTarget target in targets)
            {
                AddEntryIfMissing(snapshot, known, target.KeyPath, null);
                if (target.ValueName != null)
                {
                    AddEntryIfMissing(snapshot, known, target.KeyPath, target.ValueName);
                }

                int separator = target.KeyPath.LastIndexOf('\\');
                while (separator > 4)
                {
                    string parent = target.KeyPath.Substring(0, separator);
                    AddEntryIfMissing(snapshot, known, parent, null);
                    separator = parent.LastIndexOf('\\');
                }
            }

            ValidateSnapshot(snapshot);
            if (!snapshot.Entries.Any(entry => !entry.IsKeyOnly))
            {
                throw new InvalidDataException("No registry values were included in the backup.");
            }

            SaveSnapshotAtomically(snapshot);
        }

        public static string BuildRestoreScript()
        {
            RegistrySnapshot snapshot = LoadSnapshot();
            ValidateSnapshot(snapshot);
            if (snapshot.Entries.Count == 0 || !snapshot.Entries.Any(entry => !entry.IsKeyOnly))
            {
                throw new InvalidOperationException("The saved registry snapshot is empty.");
            }

            var commands = new List<string>();
            foreach (RegistryEntry entry in snapshot.Entries)
            {
                if (!IsSupportedEntry(entry))
                {
                    throw new InvalidDataException("The saved registry snapshot contains an unsupported entry.");
                }

                if (entry.IsKeyOnly)
                {
                    continue;
                }

                if (!entry.KeyExisted)
                {
                    continue;
                }

                commands.Add(BuildValueRestoreCommand(entry));
            }

            foreach (RegistryEntry entry in snapshot.Entries
                .Where(item => item.IsKeyOnly && !item.KeyExisted)
                .OrderByDescending(item => item.KeyPath.Length))
            {
                string cleanupCommand = BuildEmptyKeyCleanupCommand(entry.KeyPath);
                if (!String.IsNullOrEmpty(cleanupCommand))
                {
                    commands.Add(cleanupCommand);
                }
            }

            if (commands.Count == 0)
            {
                throw new InvalidDataException("The saved registry snapshot contains nothing that can be restored.");
            }

            return String.Join(Environment.NewLine, commands);
        }

        private static string BuildValueRestoreCommand(RegistryEntry entry)
        {
            RegistryHive hive;
            string subKey;
            ParseKeyPath(entry.KeyPath, out hive, out subKey);

            string root = hive == RegistryHive.CurrentUser
                ? "[Microsoft.Win32.Registry]::CurrentUser"
                : "[Microsoft.Win32.Registry]::LocalMachine";
            string escapedSubKey = EscapePowerShellString(subKey);
            string escapedName = EscapePowerShellString(entry.ValueName);
            var commands = new List<string>
            {
                "$registryKey = " + root + ".OpenSubKey('" + escapedSubKey + "', $true)",
                "if ($null -eq $registryKey) { $registryKey = " + root + ".CreateSubKey('" + escapedSubKey + "') }",
                "if ($null -eq $registryKey) { throw 'Could not open the registry key for restore.' }",
                "try {"
            };

            if (entry.ValueExisted)
            {
                string value = FormatPowerShellValue(entry.ValueData, entry.ValueKind);
                string kind = "[Microsoft.Win32.RegistryValueKind]::" + entry.ValueKind;
                commands.Add("  $registryKey.SetValue('" + escapedName + "', " + value + ", " + kind + ")");
                commands.Add("  $actualValue = $registryKey.GetValue('" + escapedName + "', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)");
                commands.Add("  if ([string]$actualValue -cne [string](" + value + ")) { throw 'Registry restore verification failed.' }");
            }
            else
            {
                commands.Add("  $registryKey.DeleteValue('" + escapedName + "', $false)");
                commands.Add("  if ($registryKey.GetValueNames() -contains '" + escapedName + "') { throw 'Registry value removal verification failed.' }");
            }

            commands.Add("} finally { $registryKey.Dispose() }");
            return String.Join(Environment.NewLine, commands);
        }

        private static string BuildEmptyKeyCleanupCommand(string keyPath)
        {
            RegistryHive hive;
            string subKey;
            ParseKeyPath(keyPath, out hive, out subKey);

            int separator = subKey.LastIndexOf('\\');
            if (separator < 0)
            {
                return String.Empty;
            }

            string root = hive == RegistryHive.CurrentUser
                ? "[Microsoft.Win32.Registry]::CurrentUser"
                : "[Microsoft.Win32.Registry]::LocalMachine";
            string parent = EscapePowerShellString(subKey.Substring(0, separator));
            string child = EscapePowerShellString(subKey.Substring(separator + 1));
            return String.Join(Environment.NewLine, new[]
            {
                "$registryParent = " + root + ".OpenSubKey('" + parent + "', $true)",
                "if ($null -ne $registryParent) {",
                "  try {",
                "    $registryChild = $registryParent.OpenSubKey('" + child + "')",
                "    if ($null -ne $registryChild) {",
                "      try { $isEmpty = ($registryChild.GetSubKeyNames().Length -eq 0) -and ($registryChild.GetValueNames().Length -eq 0) } finally { $registryChild.Dispose() }",
                "      if ($isEmpty) { $registryParent.DeleteSubKey('" + child + "', $false) }",
                "    }",
                "  } finally { $registryParent.Dispose() }",
                "}"
            });
        }

        private static void SaveSnapshotAtomically(RegistrySnapshot snapshot)
        {
            string directory = Path.GetDirectoryName(SnapshotPath);
            Directory.CreateDirectory(directory);
            string temporaryPath = SnapshotPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new XmlSerializer(typeof(RegistrySnapshot)).Serialize(stream, snapshot);
                    stream.Flush(true);
                }

                if (File.Exists(SnapshotPath))
                {
                    File.Replace(temporaryPath, SnapshotPath, null);
                }
                else
                {
                    File.Move(temporaryPath, SnapshotPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static void ValidateSnapshot(RegistrySnapshot snapshot)
        {
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var keyStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (RegistryEntry entry in snapshot.Entries)
            {
                if (!IsSupportedEntry(entry) || !known.Add(GetEntryId(entry)))
                {
                    throw new InvalidDataException("The saved registry snapshot contains an invalid or duplicate entry.");
                }

                if (entry.IsKeyOnly)
                {
                    keyStates.Add(entry.KeyPath, entry.KeyExisted);
                }
            }

            foreach (RegistryEntry entry in snapshot.Entries.Where(item => !item.IsKeyOnly))
            {
                bool keyExisted;
                if (!keyStates.TryGetValue(entry.KeyPath, out keyExisted) || keyExisted != entry.KeyExisted)
                {
                    throw new InvalidDataException("The saved registry snapshot has inconsistent key state.");
                }
            }
        }

        private static bool IsSupportedEntry(RegistryEntry entry)
        {
            if (entry == null || String.IsNullOrWhiteSpace(entry.KeyPath))
            {
                return false;
            }

            if (entry.IsKeyOnly)
            {
                return entry.ValueName == null &&
                    entry.KeyPath.IndexOf('\\') > 0 &&
                    SupportedKeyRoots.Any(root =>
                    String.Equals(entry.KeyPath, root, StringComparison.OrdinalIgnoreCase) ||
                    root.StartsWith(entry.KeyPath + "\\", StringComparison.OrdinalIgnoreCase));
            }

            string expectedKind = null;
            if (String.Equals(entry.KeyPath, SupportedKeyRoots[0], StringComparison.OrdinalIgnoreCase) &&
                entry.ValueName == "SubscribedContent-338388Enabled")
            {
                expectedKind = "DWord";
            }
            else if (String.Equals(entry.KeyPath, SupportedKeyRoots[1], StringComparison.OrdinalIgnoreCase) &&
                entry.ValueName == "AllowTelemetry")
            {
                expectedKind = "DWord";
            }
            else if (String.Equals(entry.KeyPath, SupportedKeyRoots[2], StringComparison.OrdinalIgnoreCase) &&
                entry.ValueName == "TurnOffWindowsCopilot")
            {
                expectedKind = "DWord";
            }
            else if (String.Equals(entry.KeyPath, SupportedKeyRoots[3], StringComparison.OrdinalIgnoreCase) &&
                entry.ValueName == "TaskbarAl")
            {
                expectedKind = "DWord";
            }
            else if (String.Equals(entry.KeyPath, SupportedKeyRoots[5], StringComparison.OrdinalIgnoreCase) &&
                entry.ValueName == String.Empty)
            {
                expectedKind = "String";
            }

            if (expectedKind == null || (entry.ValueExisted && !entry.KeyExisted))
            {
                return false;
            }

            if (!entry.ValueExisted)
            {
                return true;
            }

            if (!String.Equals(entry.ValueKind, expectedKind, StringComparison.Ordinal) || entry.ValueData == null)
            {
                return false;
            }

            if (expectedKind == "DWord")
            {
                int ignored;
                return Int32.TryParse(entry.ValueData, NumberStyles.Integer, CultureInfo.InvariantCulture, out ignored);
            }

            return true;
        }

        public static void ClearSnapshot()
        {
            if (File.Exists(SnapshotPath))
            {
                File.Delete(SnapshotPath);
            }
        }

        private static void AddEntryIfMissing(RegistrySnapshot snapshot, ISet<string> known, string keyPath, string valueName)
        {
            bool isKeyOnly = valueName == null;
            string registryValueName = valueName == "(default)" ? String.Empty : valueName;
            string id = keyPath + "|" + (isKeyOnly ? "<KEY>" : registryValueName);
            if (!known.Add(id))
            {
                return;
            }

            RegistryHive hive;
            string subKey;
            ParseKeyPath(keyPath, out hive, out subKey);
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            using (RegistryKey key = baseKey.OpenSubKey(subKey, false))
            {
                var entry = new RegistryEntry
                {
                    KeyPath = keyPath,
                    ValueName = isKeyOnly ? null : registryValueName,
                    IsKeyOnly = isKeyOnly,
                    KeyExisted = key != null
                };

                if (!isKeyOnly && key != null)
                {
                    object value = key.GetValue(registryValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (value != null)
                    {
                        RegistryValueKind kind = key.GetValueKind(registryValueName);
                        if (kind != RegistryValueKind.String && kind != RegistryValueKind.DWord)
                        {
                            throw new NotSupportedException("Unsupported registry value type for backup: " + kind);
                        }

                        entry.ValueExisted = true;
                        entry.ValueKind = kind.ToString();
                        entry.ValueData = Convert.ToString(value, CultureInfo.InvariantCulture);
                    }
                }

                snapshot.Entries.Add(entry);
            }
        }

        private static RegistrySnapshot LoadSnapshot()
        {
            if (!File.Exists(SnapshotPath))
            {
                return new RegistrySnapshot();
            }

            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
            using (XmlReader reader = XmlReader.Create(SnapshotPath, settings))
            {
                RegistrySnapshot snapshot = (RegistrySnapshot)new XmlSerializer(typeof(RegistrySnapshot)).Deserialize(reader);
                if (snapshot == null || snapshot.Entries == null)
                {
                    throw new InvalidDataException("The saved registry snapshot is invalid.");
                }
                return snapshot;
            }
        }

        private static string GetEntryId(RegistryEntry entry)
        {
            return entry.KeyPath + "|" + (entry.IsKeyOnly ? "<KEY>" : entry.ValueName);
        }

        private static void ParseKeyPath(string keyPath, out RegistryHive hive, out string subKey)
        {
            int separator = keyPath.IndexOf('\\');
            if (separator < 0)
            {
                throw new ArgumentException("Invalid registry path: " + keyPath);
            }

            string root = keyPath.Substring(0, separator);
            if (String.Equals(root, "HKCU", StringComparison.OrdinalIgnoreCase))
            {
                hive = RegistryHive.CurrentUser;
            }
            else if (String.Equals(root, "HKLM", StringComparison.OrdinalIgnoreCase))
            {
                hive = RegistryHive.LocalMachine;
            }
            else
            {
                throw new ArgumentException("Unsupported registry hive: " + root);
            }

            subKey = keyPath.Substring(separator + 1);
        }

        private static string EscapePowerShellString(string value)
        {
            return value.Replace("'", "''");
        }

        private static string FormatPowerShellValue(string value, string kind)
        {
            if (kind == RegistryValueKind.DWord.ToString())
            {
                int number;
                if (!Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                {
                    throw new InvalidDataException("Invalid DWORD value in the registry snapshot.");
                }
                return number.ToString(CultureInfo.InvariantCulture);
            }

            return "'" + EscapePowerShellString(value) + "'";
        }
    }
}
