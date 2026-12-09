using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Chummer.Tests;

[TestClass]
public sealed class PortalDownloadsServiceTests
{
    [TestMethod]
    public void Manifest_download_route_resolves_files_below_the_compose_mount()
    {
        string root = Path.Combine(Path.GetTempPath(), "chummer-downloads-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "files"));
            const string fileName = "chummer-6-avalonia-win-x64-20260310-210534.zip";
            string artifact = Path.Combine(root, "files", fileName);
            File.WriteAllText(artifact, "route fixture");
            string manifestPath = Path.Combine(root, "releases.json");
            File.WriteAllText(manifestPath, """
                {"version":"retained-preview","channel":"preview","publishedAt":"2026-03-10T21:05:34Z",
                 "downloads":[{"id":"avalonia-win-x64","platform":"Windows x64",
                  "url":"/downloads/files/chummer-6-avalonia-win-x64-20260310-210534.zip","sha256":"fixture"}]}
                """);

            DownloadReleaseManifest manifest = PortalDownloadsService.LoadReleaseManifest(manifestPath, root, string.Empty);
            Assert.AreEqual(1, manifest.Downloads.Count);
            string routePath = manifest.Downloads[0].Url["/downloads/files/".Length..];
            Assert.AreEqual(artifact, PortalDownloadsService.ResolveDownloadFilePath(root, routePath));
            Assert.AreEqual(artifact, PortalDownloadsService.ResolveDownloadFilePath(Path.Combine(root, "files"), routePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void Download_route_rejects_traversal_and_rooted_sibling_paths()
    {
        string parent = Path.Combine(Path.GetTempPath(), "chummer-download-boundary-" + Guid.NewGuid().ToString("N"));
        string root = Path.Combine(parent, "downloads");
        string sibling = Path.Combine(parent, "downloads-private");
        try
        {
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(sibling);
            string outside = Path.Combine(sibling, "outside.zip");
            File.WriteAllText(outside, "boundary fixture");

            Assert.IsNull(PortalDownloadsService.ResolveDownloadFilePath(root, "../downloads-private/outside.zip"));
            Assert.IsNull(PortalDownloadsService.ResolveDownloadFilePath(root, "..\\downloads-private\\outside.zip"));
            Assert.IsNull(PortalDownloadsService.ResolveDownloadFilePath(root, outside.Replace('/', '\\')));
            Assert.IsNull(PortalDownloadsService.ResolveDownloadFilePath(root, "missing.zip"));
        }
        finally
        {
            Directory.Delete(parent, recursive: true);
        }
    }
}
