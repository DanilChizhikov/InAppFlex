using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace DTech.InAppFlex.Editor.Update
{
    internal sealed class RegistryFeed : IVersionFeed
    {
        private readonly string _packageName;

        public RegistryFeed(string packageName)
        {
            _packageName = packageName;
        }

        public async Task<UpdateTarget> FetchLatestAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SearchRequest request = Client.Search(_packageName);
            await EditorRequests.WaitAsync(request, cancellationToken);
            if (request.Status != StatusCode.Success)
            {
                throw new InvalidOperationException("Package search failed.");
            }

            UpdateTarget latest = null;
            foreach (PackageInfo info in request.Result ?? Array.Empty<PackageInfo>())
            {
                if (info.name != _packageName)
                {
                    continue;
                }

                foreach (string version in info.versions?.compatible ?? Array.Empty<string>())
                {
                    latest = VersionTags.Select(latest, version);
                }
            }

            return latest;
        }
    }
}
