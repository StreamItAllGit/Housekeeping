# Housekeeping — Stage 2 E2E Input Playbook

- **Harness:** `Dev\scripts\run_stage2_e2e.py` (Two-Build 4-Drive Sandbox via `FOUNDATION_SANDBOX_ROOT` and `exebox-stream` at `http://127.0.0.1:5005`)
- **Consolidated Launch Budget:** `3` sandbox process launches (`1`: Setup Wizard GUI; `2`: Desktop WebView2 8-module & viewport tour; `3`: `--managed-by-suite` subpath PWA + Release `ExitCode = 2` probes)

| Step | Target Window / Mode | Input Sequence | Expected Visual / State Delta |
| :--- | :--- | :--- | :--- |
| **1** | Setup Wizard (`--automation-port`) | Pointer clicks on `Launch` & `Desktop` checkboxes, keyboard type `"Wiz"` in Destination field, snapshot, click `Install Now`, wait for `Finish`, click `Finish` | `stage2_01_setup_wizard.png` (`666x583`); exits `0` with Clean Release Root (`Housekeeping.exe` + `app\`) |
| **2** | Desktop WebView2 (`HousekeepingMainForm`) | Run 8-module `[DRY RUN]` + compliance scan; press `F9` (1080p Dashboard), press `6` (Settings), press `F8` (412x915 Mobile) | `stage2_02` (`1920x1080`), `stage2_03` (`1920x1080`), `stage2_04` (`412x915`) with live terminal deltas & `0` errors |
| **3** | Managed Suite (`--managed-by-suite`) | Probe `/manifest.webmanifest`, `/sw.js`, `/api/v1/system/tailscale-qr` with `X-Forwarded-Prefix: /app/housekeeping` | HTTP `200`, scoped `/app/housekeeping` manifest & `Service-Worker-Allowed`, inline `<svg` QR |
