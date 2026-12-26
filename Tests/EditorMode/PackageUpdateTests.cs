using System;
using System.Collections.Generic;
using DTech.InAppFlex.Editor.Update;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UIElements;

namespace DTech.InAppFlex.Tests.EditorMode
{
    public sealed class PackageUpdateTests
    {
        [TestCase("v1.2.3")]
        [TestCase("1.2.3")]
        [TestCase("V1.2.3")]
        public void VersionTags_ParsesStableVersion(string reference)
        {
            Assert.That(VersionTags.Parse(reference), Is.EqualTo(new Version(1, 2, 3)));
        }

        [TestCase("1.2")]
        [TestCase("1.2.3.4")]
        [TestCase("v1.2.3-preview.1")]
        [TestCase("01.2.3")]
        [TestCase("not a version")]
        [TestCase("")]
        [TestCase(null)]
        public void VersionTags_RejectsUnsupportedVersions(string reference)
        {
            Assert.That(VersionTags.Parse(reference), Is.Null);
        }

        [Test]
        public void GitReleaseFeed_SelectsHighestPublishedStableVersionAndLiteralTag()
        {
            GitHubRelease[] releases =
            {
                new() { tag_name = "v1.9.0" },
                new() { tag_name = "1.10.0" },
                new() { tag_name = "v2.0.0", draft = true },
                new() { tag_name = "v3.0.0", prerelease = true },
                new() { tag_name = "v4.0.0-preview.1" },
                null,
            };

            UpdateTarget result = GitReleaseFeed.SelectLatest(releases);

            Assert.That(result.Version, Is.EqualTo(new Version(1, 10, 0)));
            Assert.That(result.Reference, Is.EqualTo("1.10.0"));
        }

        [Test]
        public void GitReleaseFeed_PrefersCanonicalVTagWhenBothVersionsExist()
        {
            GitHubRelease[] releases =
            {
                new() { tag_name = "v2.0.0" },
                new() { tag_name = "2.0.0" },
            };

            Assert.That(GitReleaseFeed.SelectLatest(releases).Reference, Is.EqualTo("v2.0.0"));
        }

        [Test]
        public void GitReleaseFeed_RejectsNonStableOnlyFeed()
        {
            GitHubRelease[] releases = { new() { tag_name = "beta" }, new() { tag_name = "v2.0.0", draft = true } };
            Assert.That(GitReleaseFeed.SelectLatest(releases), Is.Null);
        }

        [TestCase("https://github.com/DanilChizhikov/InAppFlex.git")]
        [TestCase("git+https://github.com/DanilChizhikov/InAppFlex.git")]
        [TestCase("git@github.com:DanilChizhikov/InAppFlex.git")]
        [TestCase("ssh://git@github.com/DanilChizhikov/InAppFlex.git")]
        public void InstalledPackage_PreservesOfficialGitUrlAndTag(string url)
        {
            string id = $"com.dtech.inappflex@{url}#v1.0.0";
            string gitUrl = InstalledPackage.GitUrlFromPackageId(id);
            var package = new InstalledPackage("com.dtech.inappflex", new Version(1, 0, 0), PackageSource.Git, gitUrl);

            Assert.That(package.CanUpdate, Is.True);
            Assert.That(package.InstallIdentifier(new UpdateTarget(new Version(2, 0, 0), "2.0.0")),
                Is.EqualTo($"{url}#2.0.0"));
        }

        [TestCase("https://github.com/OtherUser/InAppFlex.git")]
        [TestCase("https://github.com/DanilChizhikov/OtherPackage.git")]
        [TestCase("https://github.com.example.org/DanilChizhikov/InAppFlex.git")]
        [TestCase("https://token@github.com/DanilChizhikov/InAppFlex.git")]
        [TestCase("https://github.com/DanilChizhikov/InAppFlex.git?path=/OtherPackage")]
        [TestCase("file:///tmp/InAppFlex")]
        [TestCase("")]
        public void InstalledPackage_DoesNotUpdateUnrelatedSource(string url)
        {
            var package = new InstalledPackage("com.dtech.inappflex", new Version(1, 0, 0), PackageSource.Git, url);
            Assert.That(package.CanUpdate, Is.False);
            Assert.Throws<InvalidOperationException>(() =>
                package.InstallIdentifier(new UpdateTarget(new Version(2, 0, 0), "v2.0.0")));
        }

        [Test]
        public void InstalledPackage_RegistryUsesNameAndStableVersion()
        {
            var package = new InstalledPackage("com.dtech.inappflex", new Version(1, 0, 0),
                PackageSource.Registry, string.Empty, "https://package.openupm.com");
            Assert.That(package.InstallIdentifier(new UpdateTarget(new Version(2, 0, 0), "2.0.0")),
                Is.EqualTo("com.dtech.inappflex@2.0.0"));
        }

        [Test]
        public void InstalledPackage_SeparatesRegistryCacheAndInstallSources()
        {
            var first = new InstalledPackage(InstalledPackage.PackageName, new Version(1, 0, 0),
                PackageSource.Registry, string.Empty, "https://package.openupm.com");
            var otherRegistry = new InstalledPackage(InstalledPackage.PackageName, first.Current,
                PackageSource.Registry, string.Empty, "https://packages.example.com");
            var updated = new InstalledPackage(InstalledPackage.PackageName, new Version(2, 0, 0),
                PackageSource.Registry, string.Empty, first.RegistryUrl);

            Assert.That(first.CacheIdentity, Is.Not.EqualTo(otherRegistry.CacheIdentity));
            Assert.That(first.MatchesSource(otherRegistry), Is.False);
            Assert.That(first.MatchesSource(updated), Is.True);
            Assert.That(first.MatchesRegistry(first.Name, first.Source, otherRegistry.RegistryUrl), Is.False);
            Assert.That(first.MatchesRegistry(first.Name, first.Source, first.RegistryUrl), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void InstalledPackage_RejectsUnidentifiedRegistry(string registryUrl)
        {
            var package = new InstalledPackage(InstalledPackage.PackageName, new Version(1, 0, 0),
                PackageSource.Registry, string.Empty, registryUrl);
            var known = new InstalledPackage(InstalledPackage.PackageName, package.Current,
                PackageSource.Registry, string.Empty, "https://package.openupm.com");

            Assert.That(package.CanUpdate, Is.False);
            Assert.That(known.MatchesSource(package), Is.False);
            Assert.That(package.MatchesRegistry(package.Name, package.Source, registryUrl), Is.False);
            Assert.Throws<InvalidOperationException>(() =>
                package.InstallIdentifier(new UpdateTarget(new Version(2, 0, 0), "2.0.0")));
        }

        [TestCase(PackageSource.Embedded)]
        [TestCase(PackageSource.Local)]
        [TestCase(PackageSource.Unknown)]
        public void InstalledPackage_DoesNotUpdateLocalInstallations(PackageSource source)
        {
            var package = new InstalledPackage("com.dtech.inappflex", new Version(1, 0, 0), source, string.Empty);
            Assert.That(package.CanUpdate, Is.False);
        }

        [Test]
        public void ReleaseNotesLoader_SelectsPublishedNotesBetweenVersions()
        {
            GitHubRelease[] releases = GitHubApi.ParseArray<GitHubRelease>(
                @"[{""tag_name"":""1.0.0"",""body"":""old""}," +
                @"{""tag_name"":""v1.2.0"",""name"":""newest"",""body"":""two""}," +
                @"{""tag_name"":""v1.1.0"",""body"":""one""}," +
                @"{""tag_name"":""v2.0.0"",""body"":""future""}," +
                @"{""tag_name"":""v1.1.1"",""draft"":true}]");

            List<ReleaseNote> notes = ReleaseNotesLoader.Select(releases, new Version(1, 0, 0), new Version(1, 2, 0));

            Assert.That(notes.Count, Is.EqualTo(2));
            Assert.That(notes[0].Version, Is.EqualTo(new Version(1, 2, 0)));
            Assert.That(notes[1].Version, Is.EqualTo(new Version(1, 1, 0)));
            Assert.That(notes[0].Title, Is.EqualTo("newest"));
        }

        [Test]
        public void UpdateSkips_SkipsOnlySelectedAndOlderVersions()
        {
            var skipped = new UpdateSkipState { SkippedVersion = "1.1.0" };
            Assert.That(UpdateSkips.IsSuppressed(skipped, new Version(1, 1, 0)), Is.True);
            Assert.That(UpdateSkips.IsSuppressed(skipped, new Version(1, 2, 0)), Is.False);
            Assert.That(UpdateSkips.IsSuppressed(new UpdateSkipState { SkipAlways = true }, new Version(2, 0, 0)), Is.True);
        }

        [TestCase("file:///tmp/test")]
        [TestCase("javascript:alert(1)")]
        [TestCase("https://example.org/<link>")]
        [TestCase(@"https://example.org/""quoted""")]
        public void NoteRichText_RejectsUnsafeLink(string url)
        {
            Assert.That(NoteRichText.IsSafeLink(url), Is.False);
        }

        [Test]
        public void NoteRichText_AllowsOrdinaryWebLinks()
        {
            Assert.That(NoteRichText.IsSafeLink("https://github.com/DanilChizhikov/InAppFlex/releases"), Is.True);
        }

        [Test]
        public void UpdateWindow_BuildsWindowWithUpdateAndCheckControls()
        {
            var window = ScriptableObject.CreateInstance<UpdateWindow>();
            try
            {
                window.CreateGUI();
                Assert.That(window.rootVisualElement.Q<ScrollView>(), Is.Not.Null);
                Assert.That(window.rootVisualElement.Query<Button>().ToList()
                    .Exists(button => button.text == "Check again"), Is.True);
                Assert.That(window.rootVisualElement.Query<Button>().ToList()
                    .Exists(button => button.text == "Open releases"), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
            }
        }
    }
}
