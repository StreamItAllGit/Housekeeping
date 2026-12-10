// @module: Housekeeping.Installer.OnlineSetup
// @purpose: Online Setup payload-URL overrides (--payload-url / HOUSEKEEPING_INSTALLER_PAYLOAD_URL), sandbox-gated loopback HTTP, and the CLI install path that downloads and SHA-256-verifies the pinned Portable.zip.
// @depends-on: System, System.Collections.Generic, System.Diagnostics, System.IO, System.Reflection, System.Threading, System.Threading.Tasks, Foundation.Core, Foundation.Installer
// @exports: HousekeepingInstallerOnlineSetup

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Foundation.Core;
using Foundation.Installer;

namespace Housekeeping.Installer;

internal static class HousekeepingInstallerOnlineSetup
{
    internal const string PayloadDownloadUrlEnvVar = "HOUSEKEEPING_INSTALLER_PAYLOAD_URL";

    internal static bool TryHandlePayloadOverrideArgs(
        string[] args,
        out string[] cleanArgs,
        out string? payloadUrlOverride,
        out bool allowLoopbackHttp,
        out string? errorMessage)
    {
        var remaining = new List<string>(args.Length);
        payloadUrlOverride = null;
        allowLoopbackHttp = false;
        errorMessage = null;

        for (int i = 0; i < args.Length; i++)
        {
            string raw = args[i] ?? string.Empty;
            string trimmed = raw.Trim();

            if (HousekeepingInstallerIntegration.TryMatchKeyValueFlag(args, ref i, trimmed, "--payload-url", out string? urlVal, out bool missingUrlVal))
            {
                if (missingUrlVal || !Uri.TryCreate(urlVal, UriKind.Absolute, out _))
                {
                    errorMessage = "Option '--payload-url' requires an absolute URL.";
                    cleanArgs = Array.Empty<string>();
                    return false;
                }
                payloadUrlOverride = urlVal!.Trim();
                continue;
            }

            if (trimmed.Equals("--allow-loopback-http", StringComparison.OrdinalIgnoreCase))
            {
                allowLoopbackHttp = true;
                continue;
            }

            remaining.Add(raw);
        }

        if (string.IsNullOrWhiteSpace(payloadUrlOverride))
        {
            string? envUrl = Environment.GetEnvironmentVariable(PayloadDownloadUrlEnvVar);
            if (!string.IsNullOrWhiteSpace(envUrl))
                payloadUrlOverride = envUrl.Trim();
        }

        cleanArgs = remaining.ToArray();
        return true;
    }

    // Plain-HTTP loopback payload hosts are only trusted inside Stage 1 isolation or the Stage 2 sandbox;
    // Release builds on a real host always require the pinned HTTPS release URL.
    internal static bool ShouldAllowLoopbackUrl(string? url, InstallerRuntimeContext ctx)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            return false;
        if (!uri.IsLoopback)
            return false;
#if DEBUG || HOUSEKEEPING_TEST_AUTOMATION
        _ = ctx;
        return true;
#else
        return ctx.IsStage1Isolated || ctx.IsSandboxActive;
#endif
    }

    internal static InstallerHostRunResult RunCliWithPayloadOverride(
        InstallerAppDescriptor descriptor,
        InstallerCliOptions cli,
        bool allowLoopbackOverride,
        Assembly payloadAssembly)
    {
        InstallerRuntimeContext? ctx = null;
        try
        {
            ctx = new InstallerRuntimeContext(cli.DataDir, cli.ConfigPath, cli.LogDir, cli.DryRun, descriptor.EnvPrefix);
            bool allowLoopback = ShouldAllowLoopbackUrl(descriptor.PayloadDownloadUrl, ctx)
                || (allowLoopbackOverride && (ctx.IsStage1Isolated || ctx.IsSandboxActive));
            var engine = new InstallerEngine(descriptor, ctx, payloadAssembly) { AllowLoopbackHttpForTesting = allowLoopback };

            if (cli.VerifyOnly)
            {
                var verify = RunSync(() => engine.VerifyPayloadAsync(cli.PayloadPath, cli.OfflineBundlePath, cli.ProfileId));
                Console.WriteLine(verify.Message);
                return new InstallerHostRunResult(verify.Valid ? 0 : 1, ctx.LogDirectory);
            }

            bool autoStart = descriptor.AllowAutoStart && cli.AutoStart;
            bool migrateLegacy = cli.MigrateLegacy || (ctx.ConfigOverride?.MigrateLegacy ?? false);
            var opts = new InstallerInstallOptions(cli.InstallDir, !cli.NoShortcuts, autoStart, cli.PayloadPath, cli.ProfileId, cli.SecondaryDir, cli.SecondaryFlagName, migrateLegacy)
            {
                OfflineBundlePath = cli.OfflineBundlePath
            };
            InstallerOperationResult res = RunSync(() => engine.InstallAsync(opts));
            Console.WriteLine(res.Message);
            if (!res.Success)
                return new InstallerHostRunResult(1, ctx.LogDirectory, res);

            if ((cli.LaunchAfter || res.WasRunningBeforeInstall) && !cli.NoLaunch && !cli.DryRun && !ctx.ShouldSuppressHostMutations)
            {
                string exe = engine.ResolveInstalledExecutablePath(res.InstallDirectory);
                if (File.Exists(exe))
                    Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = res.InstallDirectory, UseShellExecute = true });
            }

            return new InstallerHostRunResult(0, ctx.LogDirectory, res);
        }
        catch (Exception ex)
        {
            int code = SandboxEnvironmentSeam.IsContainmentViolation(ex) ? SandboxEnvironmentSeam.ContainmentExitCode : 1;
            ctx?.WriteLog("ERROR", $"Online payload setup failed (ExitCode={code}): {ex.Message}");
            Console.Error.WriteLine($"Setup error: {ex.Message}");
            return new InstallerHostRunResult(code, ctx?.LogDirectory);
        }
    }

    private static T RunSync<T>(Func<Task<T>> work) =>
        SynchronizationContext.Current != null
            ? Task.Run(work).GetAwaiter().GetResult()
            : work().GetAwaiter().GetResult();
}
