using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace DTech.InAppFlex.Editor.Update
{
    internal static class PackageUpdates
    {
        public static event Action OnChanged;

        private const string Tag = "[InAppFlex]";
        private const string IdentityKey = "DTech.InAppFlex.Update.Identity";
        private const string LatestKey = "DTech.InAppFlex.Update.Latest";

        private static InstalledPackage _package;
        private static UpdateTarget _target;
        private static Task _check = Task.CompletedTask;

        public static UpdateStatus Status { get; private set; }
        public static Version Current => _package.Current;
        public static Version Latest => _target?.Version;
        public static bool InstallFailed { get; private set; }

        public static void EnsureChecked()
        {
            if (Status != UpdateStatus.Unknown || !TryResolve())
            {
                return;
            }

            if (SessionState.GetString(IdentityKey, string.Empty) == _package.CacheIdentity)
            {
                string reference = SessionState.GetString(LatestKey, string.Empty);
                UpdateTarget cached = VersionTags.Select(null, reference);
                if (cached != null)
                {
                    Apply(cached);
                    return;
                }
            }

            _check = CheckAsync(CreateFeed(), EditorRequests.Lifetime);
        }

        public static Task RecheckAsync()
        {
            if (Status == UpdateStatus.Installing)
            {
                return Task.CompletedTask;
            }

            if (Status != UpdateStatus.Checking && TryResolve())
            {
                _check = CheckAsync(CreateFeed(), EditorRequests.Lifetime);
            }

            return _check;
        }

        public static async Task InstallAsync(CancellationToken cancellationToken)
        {
            if (Status != UpdateStatus.Available || _target == null)
            {
                return;
            }

            UpdateTarget target = _target;
            if (!InstalledPackage.TryResolve(out InstalledPackage package) ||
                package.CacheIdentity != _package.CacheIdentity)
            {
                await RecheckAsync();
                return;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            InstallFailed = false;
            SetStatus(UpdateStatus.Installing);
            try
            {
                if (package.Source == PackageSource.Registry &&
                    (await new RegistryFeed(package).FetchLatestAsync(cancellationToken))?.Version != target.Version)
                {
                    throw new InvalidOperationException("The configured registry or available version changed. Check again.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                AddRequest request = Client.Add(package.InstallIdentifier(target));
                await EditorRequests.WaitAsync(request, cancellationToken);
                InstalledPackage installed = request.Status == StatusCode.Success
                    ? InstalledPackage.FromPackageInfo(request.Result)
                    : default;
                if (!package.MatchesSource(installed) || installed.Current != target.Version)
                {
                    throw new InvalidOperationException("Package update failed or returned a different source or version.");
                }

                _package = installed;
                SaveCache();
                SetStatus(UpdateStatus.UpToDate);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested ||
                EditorRequests.Lifetime.IsCancellationRequested)
            {
            }
            catch (Exception)
            {
                InstallFailed = true;
                Debug.LogWarning($"{Tag} Update to v{target.Version} failed. See Package Manager for details.");
                SetStatus(UpdateStatus.Available);
            }
        }

        private static bool TryResolve()
        {
            if (InstalledPackage.TryResolve(out _package))
            {
                return true;
            }

            _target = null;
            SetStatus(UpdateStatus.Unsupported);
            return false;
        }

        private static IVersionFeed CreateFeed()
        {
            return _package.Source == PackageSource.Git ? new GitReleaseFeed() : new RegistryFeed(_package);
        }

        private static async Task CheckAsync(IVersionFeed feed, CancellationToken cancellationToken)
        {
            _target = null;
            InstallFailed = false;
            SessionState.EraseString(IdentityKey);
            SetStatus(UpdateStatus.Checking);
            try
            {
                UpdateTarget latest = await feed.FetchLatestAsync(cancellationToken);
                if (latest == null)
                {
                    throw new InvalidOperationException("No published stable versions found.");
                }

                Apply(latest);
                SaveCache();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception)
            {
                Debug.LogWarning($"{Tag} Could not check for updates. Check the connection and try again.");
                SetStatus(UpdateStatus.Failed);
            }
        }

        private static void Apply(UpdateTarget latest)
        {
            _target = latest;
            UpdateStatus status = latest != null && latest.Version > _package.Current
                ? UpdateStatus.Available
                : UpdateStatus.UpToDate;
            SetStatus(status);
        }

        private static void SaveCache()
        {
            SessionState.SetString(IdentityKey, _package.CacheIdentity);
            SessionState.SetString(LatestKey, _target?.Reference ?? string.Empty);
        }

        private static void SetStatus(UpdateStatus status)
        {
            Status = status;
            OnChanged?.Invoke();
        }
    }
}
