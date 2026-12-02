# Product Design Document: Housekeeping

**Archetype:** `DESKTOP_SUITE` *(Mixins: `TOOL_DAEMON`, `WEB_MOBILE_EXT`)*  
**Status:** `Active Living Spec`  
**Current Baseline:** `v0.2.1` · **Active Design Target:** `v0.3.0`  
**Last Updated:** 2026-12-02  
**Charter Anchor:** [CHARTER.md](CHARTER.md)

---

## 1. Executive Summary & Core Vision
- **Elevator Pitch:** Housekeeping is a local-first Windows tray daemon and responsive web workstation that automates multi-tier video transcoding, `.7z` archive hygiene, cryptographic bit-rot verification, `rclone` cloud sync, Humble Bundle mirroring, and game launcher generation across local and NAS drives.
- **Primary Audience & Context:** Windows power users, retro/media collectors, and home-server operators running unattended scheduled maintenance either standalone or embedded inside the `Mother` suite gateway (`/app/housekeeping/`) and Tailscale Serve mobile PWA.
- **Core Design Pillars:**
  1. **Unattended Crash-Safe Pipelines:** Every job and queue persists `interrupted_run_checkpoint.json` and `pending_swaps.json` atomically so graceful shutdowns, upgrades, and network drops resume cleanly without lost work.
  2. **Strict Path & Suite Containment:** All state, `rclone` configs/caches, cookie keys, and logs remain strictly inside `--data-dir` and `--log-dir`, with fail-closed `ExitCode = 2` (Release automation guard) and `ExitCode = 3` (sandbox escape guard).
  3. **Sister-App Coexistence:** Directory `.hklock` sentinels, `.coexistence.json` (`v2`) presets, `.redroom-part` guards, and 4-mode `.hash` / `.archive_hashes.json` sidecars eliminate double-hashing and file races with peer suite tools.
  4. **Full Observability:** Every control displays concise 2-line hover tooltips, `--doctor` emits machine-readable health JSON, and SignalR streams live coalesced logs to a drag-resizable dual-pane terminal.

## 2. Creative Boundaries & Hard Non-Goals
> This living document captures the full product design on paper; milestone phasing (`v0.2.x`, `v0.3.0`, `v0.4.0`, `v1.0.0` GA, `v1.1.0–v2.0.0`) lives in [ROADMAP.md](ROADMAP.md).
- **Full-Vision Design on Paper:** Progresses from single-host 8-module orchestration (`v0.2.x`), through `Foundation` SDK convergence, granular `data\config\settings*.json` + DPAPI secrets, and soft-delete quarantine + SQLite WAL (`v0.3.0`) and `.NET 10 LTS` modularization (`v0.4.0`), up to distributed `hk-worker` clusters, resumable chunked WAN transfers, scheduled pool scrubbing, and FastMCP integration (`v1.1.0–v2.0.0`).
- **Hard Non-Goals (Charter Alignment):** Never bundles copyrighted ROMs/media/DATs, never embeds sibling app UIs directly, and never exposes raw shell execution to unauthenticated remote callers.

## 3. Spoke Routing Map
> Housekeeping currently consolidates its design spec in this single hub file (`<= 250` lines). Dedicated `DESIGN.<Topic>.md` spokes will be split flat inside `Dev\docs\` only when approaching `~450–600` lines or during `v0.3.0` / `v1.1.0` deep-dives.

| Domain / Topic | Maturity | Target Version | Document | Summary |
| :--- | :--- | :--- | :--- | :--- |
| **Desktop & Suite Shell, 8 Modules & Coexistence** | `Implemented` | `v0.2.1` | [DESIGN.md](DESIGN.md) | Tray/WebView2 host, `Mother` subpath PWA, 8 modules, checkpoint recovery, `.hklock`/`.hash` coexistence. |
| **SDK Convergence, Granular Config & Quarantine** | `Schema-Gated` | `v0.3.0` | [DESIGN.md](DESIGN.md) | `Foundation.Sidecars`/`@foundation/ui`, 4-file `camelCase` `v5` `data\config\settings*.json`, `secrets.dpapi`, `data\quarantine\` + 3-table SQLite WAL (`housekeeping.db`). |

## 4. Core Product Design (`DESKTOP_SUITE` + `TOOL_DAEMON` + `WEB_MOBILE_EXT`)

### A. Shell & Information Architecture
- **Navigation Hierarchy:** Persistent amber (`#f59e0b`) left sidebar rail (`220px` expanded / `56px` collapsed via `Ctrl+B`) on desktop, docked `<MobileBottomNavBar />` (`<= 820px`) on mobile, `Ctrl+K` omni-search, and `?` shortcuts reference. Primary views: `Dashboard`, `Queues & Jobs`, `Modules`, `Compliance Reports`, `Fleet Nodes`, `Settings`, and `History`.
- **Persistent Shell Telemetry:** Header displays live connection/suite mode, `v<Version>` badge (in both Settings and unobtrusive shell chrome for pre-`1.0.0` builds), `Stop Current Job` vs. `Stop Entire Queue` controls, consolidated drive space strip opening `DrivesTableModal`, and docked `S`/`M`/`L` drag-resizable `DualPaneTerminal`.
- **Tooltips & Accessibility:** Every checkbox and table header carries `.hk-has-hint` with a 2-line descriptive `title` tooltip verified statically (`verify_ui_hints.mjs`), using `light-dark()` theming, `tabular-nums` KPIs, and `<dialog>` semantics.

### B. Primary Workflows & State Behavior
- **Queue & Interrupted-Run Recovery:** Manual, chained, and monotonic-UTC scheduled runs queue at most one pending entry per distinct queue/job (`PendingRuns`). Mid-shutdown interruptions preserve `interrupted_run_checkpoint.json`; explicit user `Stop Entire Queue` or clean completion clears the checkpoint atomically under serialized I/O locks so stale writes never resurrect completed runs.
- **Dry-Run & Safe Commit:** Operators can preview any queue or compliance scan with `--dry-run`; `.partial` video encodes are probed with `FileShare.None` (`PendingSwapService`) before `File.Move(overwrite: true)` so active playback or SMB locks never cause data loss.
- **4-State UI Contract:** Every list/view handles Empty onboarding (starter job generator & `settings.example.json` seeding), Scanning/Running (live SignalR progress + cancel), Populated (multi-select, sort, CSV/JSON export), and Contention/Error (`.hklock` coexistence banner & `--doctor` actionable remediation).

### C. Conceptual Data Model & Security Boundaries (`v0.2.x` -> `v0.3.0`)
- **`v0.2.x` Baseline Persistence:** Atomic `{target}.{pid}.{guid}.tmp` copy-on-write JSON (`settings.json` `ConfigVersion = 4`, `history.json`, `compliance_reports.json`, `pending_swaps.json`, `interrupted_run_checkpoint.json`), 20-snapshot `backups\config_snapshots\`, `<dataDir>\.hk_cookie_secret.key` with strict ACLs, and `<dataDir>\rclone\` isolation.
- **`v0.3.0` Target Persistence (Schema-Gated):**
  - **4-File `v5` `camelCase` Config Split (`data\config\`):** `settings.json` (core app, UI `layout`, `themeMode`, `density`, `webServer`, `greenroomIntegration`, `toolPaths`, `remoteNodes`, `secretVaultPath`), `settings.notifications.json` (toast/Discord/watchdog rules), `settings.scheduler.json` (`activeQueueId`, `namedQueues`, `definedJobs`, master schedule fallback, process guard), and `settings.modules.json` (`handBrakeProfiles` + 8 module default templates; reserving `data\config\profiles.json` for `v1.1.0` `PROF-01`), backed by 20-snapshot `data\config_history\` and `.bak` recovery.
  - **DPAPI Secrets & Quarantine + SQLite WAL:** Move all 6 plaintext secrets and the cookie signing key into `data\secrets.dpapi`, add quota-capped `data\quarantine\quarantine.manifest.json` (`quarantineMaxBytes`, `quarantineRetentionDays`), and migrate quarantine entries, run history, and compliance reports into 3-table SQLite WAL (`data\housekeeping.db`, `Dev\migrations\0001_initial_schema.sql`, `VACUUM INTO` hot backups) while keeping transient `pending_swaps.json` and `interrupted_run_checkpoint.json` as atomic JSON.

### D. Suite Integration & Production Safety
- **Mother Gateway & CLI Overrides:** Supports `--managed-by-suite --suite-id mother --bind 127.0.0.1`, `Global\Mother_Housekeeping_Mutex`, `X-Forwarded-Prefix` (`/app/housekeeping/`), dynamic scoped `/manifest.webmanifest` + `/sw.js`, offline SVG QR pairing (`/api/v1/system/tailscale-qr`), `--data-dir`, `--config`, `--log-dir`, `--port`, `--doctor`, `--status`, and `--repair-config`.
- **Clean Release Root & Dual-Build Guard:** Staged `Housekeeping.exe` launcher + `app\`, `scripts\`, `data\`, `logs\`, `backups\`; `--automation-port` / `Foundation.Automation` compiled strictly for Debug/TestAutomation builds (`ExitCode = 2` fail-closed in Release).

## 5. High-Level Technical Direction
- **Ground-Truth Code & API Maps:** Exact module boundaries, file registries, REST routes, SignalR events, and `.hash` / `.coexistence.json` / `.hklock` schemas live in [ARCHITECTURE.md](ARCHITECTURE.md) and [INTERFACES.md](INTERFACES.md); operational CLI/E2E playbooks live in [USER_GUIDE.md](USER_GUIDE.md) and [OPERATIONS.md](OPERATIONS.md).

## 6. Open Design Questions
| ID | Milestone Target | Question / Trade-Off | Impacted Area | Status |
| :--- | :--- | :--- | :--- | :--- |
| `Q-01` | `v0.3.0` | Final domain split filenames under `data\config\settings*.json` beyond core `settings.json` and `profiles.json` | Config & DPAPI | Resolved (`2026-12-02`): 4-file split (`settings.json`, `settings.notifications.json`, `settings.scheduler.json`, `settings.modules.json`) + 3-table `housekeeping.db` (`0001_initial_schema.sql`) |

## 7. Design Decision & Change Log
| Date | Version | Summary of Design Decision or Revision | Affected Docs |
| :--- | :--- | :--- | :--- |
| `2026-12-02` | `v0.3.0` | Completed `HK-030` schema gate & `Q-01` design resolution: locked 4-file `data\config\settings*.json` split, 3-table SQLite WAL (`0001_initial_schema.sql`), and Standard 18 mappings; fixed `ROADMAP.md` link. | `DESIGN.md`, `ROADMAP.md`, `CHARTER.md`, `Dev\migrations\0001_initial_schema.sql` |
| `2026-11-29` | `v0.2.1` | Initial living design document synthesized from Charter, Root Quartet, and Manual Shelf with zero active-milestone blockers. | `DESIGN.md`, `CHARTER.md` |
