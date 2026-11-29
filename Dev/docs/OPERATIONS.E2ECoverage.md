# Housekeeping — Stage 2 E2E Coverage Ledger

- **Current Verified Version:** `v0.2.1` (`2026-11-29T19:38:41.785Z`)
- **Host Load Band (Baseline):** `CLEAN` (`CPU: 20%`, `RAM: 34.1%`, `GPU: 11%`, `VRAM: 1475 / 8192 MB`)
- **Summary:** `9` inventoried surfaces | `9 / 9 VERIFIED` | `0 STALE_DIFF` | `0 UNTESTED` | `0 FAILED` | `Seed: 20261129` | `hostDiffCount: 0`

| Surface ID | Kind | Entry / Selector | Status | Verified Version |
| :--- | :--- | :--- | :---: | :---: |
| `installer.wizard_gui` | Screen | `Setup.exe --automation-port` GUI controls (`Install Now`, `--suite-dir`) | `VERIFIED` | `v0.2.1` |
| `installer.silent_suite` | Mode | `--silent --profile full --suite-dir` suite install | `VERIFIED` | `v0.2.1` |
| `cli.doctor_health` | Mode | `Housekeeping.exe --doctor --data-dir --log-dir` (`ExitCode = 0`) | `VERIFIED` | `v0.2.1` |
| `desktop.dashboard_1080p` | Screen | `HousekeepingMainForm [F9]` (`1920x1080` WebView2 snapshot) | `VERIFIED` | `v0.2.1` |
| `desktop.settings_tools` | Screen | `HousekeepingMainForm [6]` (`1920x1080` Tools & HandBrake profiles) | `VERIFIED` | `v0.2.1` |
| `mobile.responsive_webview` | Screen | `HousekeepingMainForm [F8]` (`412x915` docked mobile nav) | `VERIFIED` | `v0.2.1` |
| `pipeline.8_module_dryrun` | Feature | All 8 modules `[DRY RUN]` + Archive Compliance scan + checkpoint serialization | `VERIFIED` | `v0.2.1` |
| `suite.mother_subpath_pwa` | Mode | `--managed-by-suite --bind 127.0.0.1` + `X-Forwarded-Prefix: /app/housekeeping` + SVG QR | `VERIFIED` | `v0.2.1` |
| `security.release_failclosed` | Mode | Release `Housekeeping.exe` & `Setup.exe --automation-port` (`ExitCode = 2`) | `VERIFIED` | `v0.2.1` |
