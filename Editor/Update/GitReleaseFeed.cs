using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DTech.InAppFlex.Editor.Update
{
    internal sealed class GitReleaseFeed : IVersionFeed
    {
        public async Task<UpdateTarget> FetchLatestAsync(CancellationToken cancellationToken)
        {
            GitHubRelease[] releases = await GitHubApi.GetReleasesAsync(cancellationToken);
            return SelectLatest(releases);
        }

        internal static UpdateTarget SelectLatest(IReadOnlyList<GitHubRelease> releases)
        {
            UpdateTarget latest = null;
            foreach (GitHubRelease release in releases)
            {
                if (release != null && !release.draft && !release.prerelease)
                {
                    latest = VersionTags.Select(latest, release.tag_name);
                }
            }

            return latest;
        }
    }
}
