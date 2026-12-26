using System;
using UnityEditor.PackageManager;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace DTech.InAppFlex.Editor.Update
{
    internal readonly struct InstalledPackage
    {
        internal const string PackageName = "com.dtech.inappflex";

        public string Name { get; }
        public Version Current { get; }
        public PackageSource Source { get; }
        public string GitUrl { get; }
        public string RegistryUrl { get; }

        public bool CanUpdate =>
            Current != null && Name == PackageName &&
            ((Source == PackageSource.Registry && !string.IsNullOrWhiteSpace(RegistryUrl)) ||
                (Source == PackageSource.Git && IsOfficialGitUrl(GitUrl)));

        public string CacheIdentity => $"{Name}|{Source}|{Current}|{GitUrl}|{RegistryUrl}";

        public InstalledPackage(string name, Version current, PackageSource source, string gitUrl, string registryUrl = null)
        {
            Name = name;
            Current = current;
            Source = source;
            GitUrl = gitUrl;
            RegistryUrl = registryUrl;
        }

        public static bool TryResolve(out InstalledPackage package)
        {
            package = default;
            PackageInfo info = PackageInfo.FindForAssembly(typeof(InstalledPackage).Assembly);
            if (info == null || info.name != PackageName)
            {
                return false;
            }

            package = FromPackageInfo(info);
            return info.isDirectDependency && package.CanUpdate;
        }

        public static InstalledPackage FromPackageInfo(PackageInfo info)
        {
            if (info == null)
            {
                return default;
            }

            string gitUrl = info.source == PackageSource.Git ? GitUrlFromPackageId(info.packageId) : string.Empty;
            string registryUrl = info.source == PackageSource.Registry ? info.registry?.url : string.Empty;
            return new InstalledPackage(info.name, VersionTags.Parse(info.version), info.source, gitUrl, registryUrl);
        }

        public bool MatchesRegistry(string name, PackageSource source, string registryUrl)
        {
            return CanUpdate && Source == PackageSource.Registry && Name == name && Source == source &&
                string.Equals(RegistryUrl, registryUrl, StringComparison.Ordinal);
        }

        public bool MatchesSource(InstalledPackage other)
        {
            return CanUpdate && other.CanUpdate && Name == other.Name && Source == other.Source &&
                (Source == PackageSource.Registry
                    ? MatchesRegistry(other.Name, other.Source, other.RegistryUrl)
                    : string.Equals(GitUrl, other.GitUrl, StringComparison.Ordinal));
        }

        public string InstallIdentifier(UpdateTarget target)
        {
            if (!CanUpdate || target == null || VersionTags.Parse(target.Reference) != target.Version)
            {
                throw new InvalidOperationException("The package installation source or version is unsupported.");
            }

            return Source == PackageSource.Git
                ? $"{GitUrl}#{target.Reference}"
                : $"{Name}@{target.Version}";
        }

        internal static string GitUrlFromPackageId(string packageId)
        {
            if (string.IsNullOrEmpty(packageId))
            {
                return string.Empty;
            }

            string prefix = PackageName + "@";
            string url = packageId.StartsWith(prefix, StringComparison.Ordinal)
                ? packageId.Substring(prefix.Length)
                : packageId;
            int fragment = url.LastIndexOf('#');
            return fragment >= 0 ? url.Substring(0, fragment) : url;
        }

        internal static bool IsOfficialGitUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            if (url.StartsWith("git+", StringComparison.Ordinal))
            {
                url = url.Substring(4);
            }

            const string scpPrefix = "git@github.com:";
            if (url.StartsWith(scpPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return IsRepositoryPath(url.Substring(scpPrefix.Length));
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) ||
                !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) ||
                !uri.IsDefaultPort || uri.Fragment.Length != 0 || uri.Query.Length != 0)
            {
                return false;
            }

            bool validScheme = (uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0) ||
                (uri.Scheme == "ssh" && uri.UserInfo == "git");
            return validScheme && IsRepositoryPath(uri.AbsolutePath.TrimStart('/'));
        }

        private static bool IsRepositoryPath(string path)
        {
            return string.Equals(path, "DanilChizhikov/InAppFlex", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, "DanilChizhikov/InAppFlex.git", StringComparison.OrdinalIgnoreCase);
        }
    }
}
