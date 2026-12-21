// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics.CodeAnalysis;

namespace Froststrap.Models.SettingTasks
{
    internal sealed class EnumModPresetTask<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] T> : EnumBaseTask<T> where T : struct, Enum
    {
        private readonly Dictionary<T, Dictionary<string, ModPresetFileData>> _fileDataMap = [];

        private readonly Dictionary<T, Dictionary<string, string>> _map;
        private readonly string[] _cleanupPaths;

        public EnumModPresetTask(string name, Dictionary<T, Dictionary<string, string>> map, string[]? cleanupPaths = null) : base("ModPreset", name)
        {
            _map = map;
            _cleanupPaths = cleanupPaths ?? [];

            foreach (var enumPair in _map)
            {
                var dataMap = new Dictionary<string, ModPresetFileData>();

                foreach (var resourcePair in enumPair.Value)
                {
                    var data = new ModPresetFileData(resourcePair.Key, resourcePair.Value);

                    if (data.HashMatches() && OriginalState.Equals(default(T)))
                        OriginalState = enumPair.Key;

                    dataMap[resourcePair.Key] = data;
                }

                _fileDataMap[enumPair.Key] = dataMap;
            }
        }

        public override void Execute()
        {
            _fileDataMap.TryGetValue(OriginalState, out var originalResourceMap);
            _fileDataMap.TryGetValue(NewState, out var newResourceMap);

            if (originalResourceMap != null) foreach (var (path, data) in originalResourceMap)
            {
                if (newResourceMap == null || !newResourceMap.ContainsKey(path))
                {
                    string fullPath = data.FullFilePath;
                    if (File.Exists(fullPath))
                    {
                        Filesystem.AssertReadOnly(fullPath);
                        File.Delete(fullPath);
                    }
                }
            }

            // Remove stale overrides that are not part of the newly selected preset
            // (for example leftover files from an older cursor preset).
            foreach (string path in _cleanupPaths)
            {
                if (newResourceMap != null && newResourceMap.ContainsKey(path))
                    continue;

                string[] parts = path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
                string fullPath = Path.Combine(Paths.Modifications, Path.Combine(parts));
                if (File.Exists(fullPath))
                {
                    Filesystem.AssertReadOnly(fullPath);
                    File.Delete(fullPath);
                }
            }

            if (newResourceMap != null)
            {
                foreach (var data in newResourceMap.Values)
                {
                    Directory.CreateDirectory(
                        Path.GetDirectoryName(data.FullFilePath)!
                    );

                    if (!data.HashMatches())
                    {
                        using var resourceStream = data.ResourceStream;
                        using var memoryStream = new MemoryStream();
                        resourceStream.CopyTo(memoryStream);

                        Filesystem.AssertReadOnly(data.FullFilePath);
                        File.WriteAllBytes(data.FullFilePath, memoryStream.ToArray());
                    }
                }
            }

            OriginalState = NewState;
        }
    }
}
