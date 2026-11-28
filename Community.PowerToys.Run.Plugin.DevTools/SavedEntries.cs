using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Community.PowerToys.Run.Plugin.Community.PowerToys.Run.Plugin.DevTools
{
    /// <summary>
    /// Key/value entries stored in a JSON file, reloaded whenever the file changes on disk.
    /// </summary>
    public class SavedEntriesStore
    {
        public static readonly string DefaultFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DevTools",
            "saved-entries.json"
        );

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,

            // Keep characters like `+` or `<` readable, the file is meant to be edited by hand.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private readonly object _lock = new();

        private Dictionary<string, string> _entries = new(StringComparer.OrdinalIgnoreCase);

        private (DateTime WriteTime, long Length)? _loadedFileState;

        public SavedEntriesStore(string filePath = null)
        {
            FilePath = filePath ?? DefaultFilePath;
        }

        public string FilePath { get; }

        /// <summary>
        /// Set when the file could not be read. Saving is refused meanwhile, so a broken file is never overwritten.
        /// </summary>
        private string _loadError;

        /// <summary>
        /// Return the entries sorted by key, or an error message if the file could not be read.
        /// </summary>
        public List<KeyValuePair<string, string>> GetAll(out string loadError)
        {
            lock (_lock)
            {
                ReloadIfChanged();

                loadError = _loadError;

                return _entries
                    .OrderBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
        }

        public void Set(string key, string value)
        {
            Update(entries => entries[key] = value);
        }

        public void Remove(string key)
        {
            Update(entries => entries.Remove(key));
        }

        /// <summary>
        /// Open the file in the default editor, creating it first if needed.
        /// </summary>
        public void OpenInEditor()
        {
            lock (_lock)
            {
                if (!File.Exists(FilePath))
                {
                    Write(new Dictionary<string, string>());
                }
            }

            try
            {
                Process.Start(new ProcessStartInfo(FilePath) { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                // No application is associated with .json files.
                Process.Start(new ProcessStartInfo("notepad.exe", $"\"{FilePath}\"") { UseShellExecute = true });
            }
        }

        private void Update(Action<Dictionary<string, string>> change)
        {
            lock (_lock)
            {
                // Always read the file again before writing, so a hand edit is never lost or a broken file overwritten.
                ReloadIfChanged(force: true);

                if (_loadError != null)
                {
                    throw new InvalidOperationException(_loadError);
                }

                var entries = new Dictionary<string, string>(_entries, StringComparer.OrdinalIgnoreCase);
                change(entries);

                Write(entries);
                _entries = entries;
            }
        }

        private void ReloadIfChanged(bool force = false)
        {
            var file = new FileInfo(FilePath);

            if (!file.Exists)
            {
                _entries = new(StringComparer.OrdinalIgnoreCase);
                _loadedFileState = null;
                _loadError = null;
                return;
            }

            // The write time alone can miss quick successive writes, the length makes it much less likely.
            var fileState = (file.LastWriteTimeUtc, file.Length);
            if (!force && fileState == _loadedFileState)
            {
                return;
            }

            try
            {
                var content = File.ReadAllText(FilePath);
                var entries = string.IsNullOrWhiteSpace(content)
                    ? []
                    : JsonSerializer.Deserialize<Dictionary<string, string>>(content) ?? [];

                // A hand-written `"key": null` has nothing to copy, skip it.
                _entries = new(
                    entries.Where(entry => entry.Value != null),
                    StringComparer.OrdinalIgnoreCase
                );
                _loadError = null;

                // Only remember the file on success, so a failed read (e.g. locked by an editor) is retried next time.
                _loadedFileState = fileState;
            }
            catch (Exception exception) when (exception is JsonException or IOException or ArgumentException)
            {
                // ArgumentException: two keys that only differ by case.
                _loadError = $"{Path.GetFileName(FilePath)} could not be loaded: {exception.Message}";
            }
        }

        private void Write(Dictionary<string, string> entries)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));

            var sorted = new SortedDictionary<string, string>(entries, StringComparer.OrdinalIgnoreCase);

            // Write to a temporary file first, so a crash never leaves a half-written file behind.
            var temporaryPath = FilePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(sorted, SerializerOptions));
            File.Move(temporaryPath, FilePath, overwrite: true);

            var file = new FileInfo(FilePath);
            _loadedFileState = (file.LastWriteTimeUtc, file.Length);
            _loadError = null;
        }
    }

    public class SavedEntryDataGenerator : IDataGenerator
    {
        public const string KvCommandName = "kv";
        public const string AddSubCommandName = "add";
        public const string EditSubCommandName = "edit";

        private readonly SavedEntriesStore _store;

        public SavedEntryDataGenerator(SavedEntriesStore store = null)
        {
            _store = store ?? new SavedEntriesStore();
        }

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != KvCommandName)
            {
                return null;
            }

            var parts = arguments.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var subCommand = parts.Length > 0 ? parts[0].ToLowerInvariant() : string.Empty;

            if (subCommand == AddSubCommandName)
            {
                return Add(parts.Length > 1 ? parts[1] : string.Empty);
            }

            if (subCommand == EditSubCommandName && parts.Length == 1)
            {
                return [EditValue()];
            }

            return Search(arguments.Trim());
        }

        private List<GeneratedValue> Search(string term)
        {
            var entries = _store.GetAll(out var loadError);

            if (loadError != null)
            {
                return [ErrorValue(loadError)];
            }

            if (entries.Count == 0)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = "No saved entries yet",
                        SubTitle = $"Add one with: {KvCommandName} {AddSubCommandName} <key> <value>",
                        OnSelect = () => { },
                        QueryAfterSelect = $"{KvCommandName} {AddSubCommandName}",
                    },
                ];
            }

            var matches = entries
                .Where(entry => entry.Key.StartsWith(term, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Nothing starts with the term: fall back to entries containing it, in the key or in the value.
            if (matches.Count == 0)
            {
                matches = entries
                    .Where(entry =>
                        entry.Key.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || entry.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                    )
                    .ToList();
            }

            if (matches.Count == 0)
            {
                var suggestedKey = term.Split(' ')[0];

                return
                [
                    new GeneratedValue
                    {
                        Value = $"No saved entry matches: {term}",
                        SubTitle = $"Save one with: {KvCommandName} {AddSubCommandName} {suggestedKey} <value>",
                        OnSelect = () => { },
                        QueryAfterSelect = $"{KvCommandName} {AddSubCommandName} {suggestedKey}",
                    },
                ];
            }

            var values = matches
                .Select(entry => new GeneratedValue
                {
                    Value = entry.Value,
                    Title = entry.Key,
                    SubTitle = entry.Value,
                    OnDelete = () => _store.Remove(entry.Key),
                })
                .ToList();

            if (string.IsNullOrEmpty(term))
            {
                values.Add(EditValue());
            }

            return values;
        }

        private List<GeneratedValue> Add(string arguments)
        {
            var parts = arguments.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = $"Usage: {KvCommandName} {AddSubCommandName} <key> <value>",
                        SubTitle = "The key cannot contain spaces, the value can",
                        OnSelect = () => { },
                        QueryAfterSelect = $"{KvCommandName} {AddSubCommandName} {arguments.Trim()}".TrimEnd(),
                    },
                ];
            }

            var key = parts[0];
            var value = parts[1].Trim();

            if (
                key.Equals(AddSubCommandName, StringComparison.OrdinalIgnoreCase)
                || key.Equals(EditSubCommandName, StringComparison.OrdinalIgnoreCase)
            )
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = $"\"{key}\" cannot be used as a key",
                        SubTitle = $"\"{AddSubCommandName}\" and \"{EditSubCommandName}\" are reserved",
                        OnSelect = () => { },
                        QueryAfterSelect = $"{KvCommandName} {AddSubCommandName}",
                    },
                ];
            }

            var entries = _store.GetAll(out var loadError);
            if (loadError != null)
            {
                return [ErrorValue(loadError)];
            }

            var replaces = entries.Any(entry => entry.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

            return
            [
                new GeneratedValue
                {
                    Value = value,
                    Title = $"Save {key} = {value}",
                    SubTitle = replaces
                        ? $"Press Enter to save, replacing the current value of {key}"
                        : "Press Enter to save",
                    OnSelect = () => _store.Set(key, value),
                    QueryAfterSelect = $"{KvCommandName} {key}",
                },
            ];
        }

        private GeneratedValue EditValue()
        {
            return new GeneratedValue
            {
                Value = $"Open {Path.GetFileName(_store.FilePath)}",
                SubTitle = _store.FilePath,
                OnSelect = _store.OpenInEditor,
            };
        }

        private GeneratedValue ErrorValue(string loadError)
        {
            return new GeneratedValue
            {
                Value = $"({loadError})",
                SubTitle = "Press Enter to open the file and fix it",
                OnSelect = _store.OpenInEditor,
            };
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = KvCommandName,
                    Title = $"{KvCommandName} - Copy a saved entry (e.g. a coworker's email)",
                    SubTitle =
                        $"Example: {KvCommandName} <key>, {KvCommandName} {AddSubCommandName} <key> <value>, {KvCommandName} {EditSubCommandName}",
                },
            ];
        }
    }
}
