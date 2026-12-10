// @module: Housekeeping.Tests.V022DualInstallerTests
// @purpose: Covers the v0.2.2 dual Online/Offline Setup contract: onlineSetup manifest pinning, --payload-url overrides, loopback HTTP download with SHA-256 / 404 fail-closed paths, and the foreign-product install-directory ownership guard.
// @depends-on: System, System.IO, System.IO.Compression, System.Net, System.Net.Sockets, System.Security.Cryptography, System.Text, System.Threading, System.Threading.Tasks, Foundation.Installer, Housekeeping.Installer, Xunit
// @exports: Housekeeping.Tests.V022DualInstallerTests

using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Foundation.Installer;
using Housekeeping.Installer;
using Xunit;

namespace Housekeeping.Tests
{
    public sealed class V022DualInstallerTests : IDisposable
    {
        private const string ShippedVersion = "0.2.2";
        private const string PortableName = "Housekeeping-v" + ShippedVersion + "-win-x64-Portable.zip";

        private readonly string _root = Path.Combine(Path.GetTempPath(), "hk_dual_v022_" + Guid.NewGuid().ToString("N"));

        public V022DualInstallerTests() => Directory.CreateDirectory(_root);

        public void Dispose() => TestCleanupHelper.TryDeleteDirectory(_root);

        private static string ResolveDevRoot() =>
            Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));

        private string BuildPayloadZip(string fileName, string exeName = "Housekeeping.exe")
        {
            string zipPath = Path.Combine(_root, fileName);
            using var fs = File.Create(zipPath);
            using var zip = new ZipArchive(fs, ZipArchiveMode.Create);
            WriteZipEntry(zip, exeName, "launcher-stub");
            WriteZipEntry(zip, "app/" + exeName, "app-stub");
            WriteZipEntry(zip, "app/version.txt", ShippedVersion);
            return zipPath;
        }

        private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            writer.Write(content);
        }

        private static InstallerAppDescriptor OnlineDescriptor(string baseUrl, long size, string sha256) =>
            HousekeepingInstallerRunner.CreateBaseDescriptor(ShippedVersion) with
            {
                InstallerDeliveryKind = InstallerDeliveryKinds.OnlineSetup,
                PayloadDownloadUrl = baseUrl,
                PayloadAssets = [new InstallerPayloadAsset("*", PortableName, size, sha256)]
            };

        [Fact]
        public void InstallerManifest_DeclaresOnlineSetup_PinnedToVersionedPortableZip()
        {
            string manifestPath = Path.Combine(ResolveDevRoot(), "Housekeeping.Installer", "installer.manifest.json");
            InstallerMarkupManifest manifest = InstallerManifestStore.LoadFromFile(manifestPath);

            Assert.Equal(ShippedVersion, manifest.Version);
            Assert.Equal(InstallerDeliveryKinds.OnlineSetup, manifest.InstallerDeliveryKind);
            Assert.Equal($"https://github.com/StreamItAllGit/Housekeeping/releases/download/v{ShippedVersion}", manifest.PayloadDownloadUrl);
            Assert.Contains(manifest.PayloadAssets!, a => a.FileName == PortableName);

            InstallerAppDescriptor desc = HousekeepingInstallerRunner.ResolveEffectiveDescriptor(ShippedVersion);
            Assert.True(desc.IsOnlineSetup);

            InstallerAppDescriptor overridden = HousekeepingInstallerRunner.ResolveEffectiveDescriptor(
                ShippedVersion, payloadUrlOverride: "http://127.0.0.1:1/mirror");
            Assert.Equal("http://127.0.0.1:1/mirror", overridden.PayloadDownloadUrl);
        }

        [Fact]
        public void PayloadOverrideArgs_StripOverrideFlags_AndRejectRelativeUrls()
        {
            bool ok = HousekeepingInstallerOnlineSetup.TryHandlePayloadOverrideArgs(
                ["--silent", "--payload-url", "https://mirror.example.invalid/v0.2.2", "--allow-loopback-http", "--no-launch"],
                out string[] clean, out string? url, out bool loopback, out string? err);
            Assert.True(ok, err);
            Assert.Equal(["--silent", "--no-launch"], clean);
            Assert.Equal("https://mirror.example.invalid/v0.2.2", url);
            Assert.True(loopback);

            Assert.False(HousekeepingInstallerOnlineSetup.TryHandlePayloadOverrideArgs(
                ["--payload-url=releases/v0.2.2"], out _, out _, out _, out string? relErr));
            Assert.Contains("absolute URL", relErr);
            Assert.Equal(2, HousekeepingInstallerRunner.Run(["--payload-url"], ShippedVersion, typeof(HousekeepingInstallerRunner).Assembly));
        }

        [Fact]
        public async Task OnlineSetup_LoopbackDownload_Installs_AndTamperedOr404PayloadFailsClosed()
        {
            string portableZip = BuildPayloadZip(PortableName);
            byte[] zipBytes = await File.ReadAllBytesAsync(portableZip);
            string zipSha256 = Convert.ToHexString(SHA256.HashData(zipBytes)).ToLowerInvariant();

            bool tamper = false;
            await using var server = new LoopbackAssetServer(path => path == $"/releases/v{ShippedVersion}/{PortableName}"
                ? (200, tamper ? Encoding.UTF8.GetBytes("TAMPERED-ZIP") : zipBytes)
                : (404, Array.Empty<byte>()));
            server.Start();

            InstallerAppDescriptor desc = OnlineDescriptor($"{server.BaseUrl}/releases/v{ShippedVersion}", zipBytes.Length, zipSha256);
            var ctx = new InstallerRuntimeContext(Path.Combine(_root, "iso"), null, null, false, desc.EnvPrefix);
            var engine = new InstallerEngine(desc, ctx, typeof(HousekeepingInstallerRunner).Assembly) { AllowLoopbackHttpForTesting = true };

            string okTarget = Path.Combine(_root, "online_ok");
            InstallerOperationResult ok = await engine.InstallAsync(new InstallerInstallOptions(okTarget, CreateShortcuts: false, InstallProfile: "full"));
            Assert.True(ok.Success, ok.Message);
            Assert.True(File.Exists(Path.Combine(okTarget, "Housekeeping.exe")));

            tamper = true;
            string badTarget = Path.Combine(_root, "online_bad_hash");
            InstallerOperationResult bad = await engine.InstallAsync(new InstallerInstallOptions(badTarget, CreateShortcuts: false, InstallProfile: "full"));
            Assert.False(bad.Success);
            Assert.False(File.Exists(Path.Combine(badTarget, "Housekeeping.exe")));

            var missing = new InstallerEngine(desc with { PayloadDownloadUrl = $"{server.BaseUrl}/missing" }, ctx) { AllowLoopbackHttpForTesting = true };
            string missingTarget = Path.Combine(_root, "online_404");
            InstallerOperationResult notFound = await missing.InstallAsync(new InstallerInstallOptions(missingTarget, CreateShortcuts: false, InstallProfile: "full"));
            Assert.False(notFound.Success);
            Assert.False(File.Exists(Path.Combine(missingTarget, "Housekeeping.exe")));
        }

        [Fact]
        public async Task OnlineSetup_RejectsPlainHttpLoopback_WhenNotExplicitlyAllowed()
        {
            string portableZip = BuildPayloadZip(PortableName);
            byte[] zipBytes = await File.ReadAllBytesAsync(portableZip);
            await using var server = new LoopbackAssetServer(_ => (200, zipBytes));
            server.Start();

            InstallerAppDescriptor desc = OnlineDescriptor(server.BaseUrl, zipBytes.Length, Convert.ToHexString(SHA256.HashData(zipBytes)).ToLowerInvariant());
            var ctx = new InstallerRuntimeContext(Path.Combine(_root, "iso_strict"), null, null, false, desc.EnvPrefix);
            var engine = new InstallerEngine(desc, ctx, typeof(HousekeepingInstallerRunner).Assembly);

            string target = Path.Combine(_root, "online_strict");
            InstallerOperationResult res = await engine.InstallAsync(new InstallerInstallOptions(target, CreateShortcuts: false, InstallProfile: "full"));
            Assert.False(res.Success);
            Assert.False(File.Exists(Path.Combine(target, "Housekeeping.exe")));
        }

        [Fact]
        public async Task InstallDirectoryOwnership_RefusesToOverwriteOrUninstallSisterApp()
        {
            string sharedTarget = Path.Combine(_root, "StreamItAll", "Mother", "ShadowLibrary");
            var slDesc = new InstallerAppDescriptor("ShadowLibrary", "ShadowLibrary", "StreamItAll", "0.3.1", MainExecutableRelativePath: "ShadowLibrary.exe");
            var slCtx = new InstallerRuntimeContext(Path.Combine(_root, "sl_iso"), null, null, false, "SHADOWLIBRARY");
            InstallerOperationResult slInstall = await new InstallerEngine(slDesc, slCtx).InstallAsync(new InstallerInstallOptions(
                ExplicitInstallDir: sharedTarget, CreateShortcuts: false, ExternalPayloadPath: BuildPayloadZip("sl.zip", "ShadowLibrary.exe")));
            Assert.True(slInstall.Success, slInstall.Message);
            File.WriteAllText(Path.Combine(sharedTarget, "data", "settings.json"), "{\"owner\":\"shadowlibrary\"}", Encoding.UTF8);

            InstallerAppDescriptor hkDesc = HousekeepingInstallerRunner.CreateBaseDescriptor(ShippedVersion);
            var hkCtx = new InstallerRuntimeContext(Path.Combine(_root, "hk_iso"), null, null, false, hkDesc.EnvPrefix);
            var hkEngine = new InstallerEngine(hkDesc, hkCtx, typeof(HousekeepingInstallerRunner).Assembly);
            Assert.Equal(InstallDirectoryOwnership.OwnedByForeignProduct, hkEngine.CheckDirectoryOwnership(sharedTarget).Status);

            InstallerOperationResult overwrite = await hkEngine.InstallAsync(new InstallerInstallOptions(
                ExplicitInstallDir: sharedTarget, CreateShortcuts: false, ExternalPayloadPath: BuildPayloadZip("hk.zip")));
            Assert.False(overwrite.Success);
            Assert.Contains("ProductMismatch", overwrite.Message);
            Assert.False(File.Exists(Path.Combine(sharedTarget, "Housekeeping.exe")));

            InstallerOperationResult uninstall = await hkEngine.UninstallAsync(sharedTarget, purgeData: true);
            Assert.False(uninstall.Success);
            Assert.True(File.Exists(Path.Combine(sharedTarget, "data", "settings.json")));
            Assert.True(File.Exists(Path.Combine(sharedTarget, "ShadowLibrary.exe")));
        }

        private sealed class LoopbackAssetServer(Func<string, (int Status, byte[] Body)> handler) : IAsyncDisposable
        {
            private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
            private readonly CancellationTokenSource _cts = new();
            private Task? _loop;

            public string BaseUrl { get; private set; } = string.Empty;

            public void Start()
            {
                _listener.Start();
                BaseUrl = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
                _loop = Task.Run(AcceptLoopAsync);
            }

            private async Task AcceptLoopAsync()
            {
                while (!_cts.IsCancellationRequested)
                {
                    TcpClient client;
                    try
                    {
                        client = await _listener.AcceptTcpClientAsync(_cts.Token);
                    }
                    catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
                    {
                        return;
                    }
                    _ = Task.Run(() => ServeAsync(client));
                }
            }

            private async Task ServeAsync(TcpClient client)
            {
                using (client)
                await using (NetworkStream stream = client.GetStream())
                {
                    byte[] buffer = new byte[4096];
                    int read = await stream.ReadAsync(buffer);
                    if (read <= 0)
                        return;

                    string path = Encoding.ASCII.GetString(buffer, 0, read).Split(' ', 3)[1].Split('?', 2)[0];
                    (int status, byte[] body) = handler(path);
                    string reason = status == 200 ? "OK" : "Not Found";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} {reason}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n"));
                    if (body.Length > 0)
                        await stream.WriteAsync(body);
                }
            }

            public async ValueTask DisposeAsync()
            {
                _cts.Cancel();
                _listener.Stop();
                if (_loop is not null)
                    await _loop;
                _cts.Dispose();
            }
        }
    }
}
