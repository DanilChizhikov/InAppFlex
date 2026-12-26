using System;
using System.Globalization;

namespace DTech.InAppFlex.Editor.Update
{
    internal static class VersionTags
    {
        public static Version Parse(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                return null;
            }

            string value = tag.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(1);
            }

            string[] parts = value.Split('.');
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int patch))
            {
                return null;
            }

            var version = new Version(major, minor, patch);
            return value == version.ToString() ? version : null;
        }

        public static UpdateTarget Select(UpdateTarget current, string reference)
        {
            Version version = Parse(reference);
            if (version == null || reference.Trim() != reference)
            {
                return current;
            }

            if (current == null || version > current.Version ||
                (version == current.Version && reference == $"v{version}"))
            {
                return new UpdateTarget(version, reference);
            }

            return current;
        }
    }
}
