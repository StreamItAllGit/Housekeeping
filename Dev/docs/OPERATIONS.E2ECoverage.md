# Housekeeping — Stage 2 E2E Coverage Ledger

- **Current Verified Version:** `v0.2.2` (`2026-12-10T14:30:37.000Z`)
- **Host Load Band (Baseline):** `CLEAN` (`CPU: 20%`, `RAM: 34.1%`, `GPU: 11%`, `VRAM: 1475 / 8192 MB`)
- **Summary:** `9` inventoried surfaces | `9 / 9 VERIFIED` | `0 STALE_DIFF` | `0 UNTESTED` | `0 FAILED` | `Seed: 20261129` | `hostDiffCount: 0`

| Surface ID | Kind | Entry / Selector | Status | Verified Version |
| :--- | :--- | :--- | :---: | :---: |
| `installer.wizard_gui` | Screen | `Setup.exe --automation-port` GUI controls (`Install Now`, `--suite-dir`) | `VERIFIED` | `v0.2.2` |
| `installer.silent_suite` | Mode | `--silent --profile full --suite-dir` suite install | `VERIFIED` | `v0.2.2` |
| `cli.doctor_health` | Mode | `Housekeeping.exe --doctor --data-dir --log-dir` (`ExitCode = 0`) | `VERIFIED` | `v0.2.2` |
| `desktop.dashboard_1080p` | Screen | `HousekeepingMainForm [F9]` (`1920x1080` WebView2 snapshot) | `VERIFIED` | `v0.2.2` |
| `desktop.settings_tools` | Screen | `HousekeepingMainForm [6]` (`1920x1080` Tools & HandBrake profiles) | `VERIFIED` | `v0.2.2` |
| `mobile.responsive_webview` | Screen | `HousekeepingMainForm [F8]` (`412x915` docked mobile nav) | `VERIFIED` | `v0.2.2` |
| `pipeline.8_module_dryrun` | Feature | All 8 modules `[DRY RUN]` + Archive Compliance scan + checkpoint serialization | `VERIFIED` | `v0.2.2` |
| `suite.mother_subpath_pwa` | Mode | `--managed-by-suite --bind 127.0.0.1` + `X-Forwarded-Prefix: /app/housekeeping` + SVG QR | `VERIFIED` | `v0.2.2` |
| `security.release_failclosed` | Mode | Release `Housekeeping.exe` & `Setup.exe --automation-port` (`ExitCode = 2`) | `VERIFIED` | `v0.2.2` |
| `installer.offline_verify` | Mode | Shipped `Offline-Setup.exe --verify` (embedded payload, zero network) | `VERIFIED` | `v0.2.2` |
| `installer.upgrade_prev` | Mode | `Setup-v0.2.1` silent install -> `Offline-Setup-v0.2.2` in-place upgrade, `data\` preserved | `VERIFIED` | `v0.2.2` |
| `installer.online_mirror` | Mode | Shipped Online `Setup.exe --payload-url` sandbox mirror: pinned SHA-256 pass, tampered zip rejected | `VERIFIED` | `v0.2.2` |
