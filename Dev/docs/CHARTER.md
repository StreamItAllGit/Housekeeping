# Project Charter: Housekeeping

**Status:** Active (Public Beta `v0.2.1`)  
**Last Updated:** 2026-11-29  
**Primary Audience:** Windows power users, home-lab/NAS operators, and Mother suite users running unattended media, archive, and cloud-sync maintenance

---

## 1. Core Identity & Mission
Housekeeping is a persistent Windows system tray daemon and local/Tailnet web workstation that automates multi-tier video transcoding, archive compliance, cryptographic bit-rot auditing, cloud synchronization, and game library launcher generation across local disks and NAS shares. It exists so storage-heavy home setups can run unattended maintenance safely without corrupting active downloads, colliding with sister apps, or leaking secrets across machines. Success means deterministic, crash-resilient pipelines that respect every lock, containment boundary, and operator recovery checkpoint.

## 2. Who It Is For (and Not For)
- **Built For:** Operators managing multi-drive media libraries, raw video captures, compressed `.7z` archives, Humble Bundle mirrors, and `rclone` cloud remotes who want one local web dashboard (desktop WebView2 or mobile Tailscale PWA) and safe suite coordination.
- **Not Built For:** Users seeking an interactive emulator frontend, a ROM/media piracy browser, a cloud SaaS relay, or an invasive background agent that touches unconfigured host folders or retail assets.

## 3. Non-Negotiable Principles
1. **Zero Data Loss & Exclusive Handle Discipline:** Never delete a destination file before verifying exclusive write access on `.partial` encodes or staging files (`{pid}.{guid}.tmp` atomic copy-on-write with 20-snapshot rollback).
2. **Coexistence Before Speed:** Respect active peer `.hklock` sentinels, `.redroom-part` staging files, `{edition-*}` tags, and `.coexistence.json` vault delegation so sister applications never perform duplicate hashing or mid-write file collisions.
3. **Strict Path & Secret Containment:** Keep all runtime state, `rclone` configs/caches, WebView2 caches, and signing keys strictly inside `--data-dir`, keep logs inside `--log-dir` (zero secrets in logs), and fail closed when sandboxed or invoked with unsupported automation flags in Release builds.
4. **Bring Your Own Media & Clean-Room Boundaries:** Bundle zero copyrighted ROMs, BIOS firmware, media files, or commercial DAT catalogs, and never redistribute third-party binaries (`MediaInfo.dll`, `7z.exe`, `HandBrakeCLI.exe`, `rclone.exe`) inside source control.

## 4. Hard Boundaries & Non-Goals
- **Explicit Non-Goals:**
  - Never become a game library frontend, metadata scraper UI, or emulation launcher catalog (Module 4 remains strictly a decoupled batch packager/sync helper).
  - Never bypass Mother suite containment or open unauthenticated raw shell execution to non-loopback callers.
- **Ecosystem & Ownership Seams:**
  - Owns the 8-module storage automation engine, queue/checkpoint orchestrator, local/subpath Kestrel + React PWA UI, and Clean Release Root packaging.
  - Reuses the upstream `Foundation` SDK (`Foundation.Core`, `Foundation.Installer`, `Foundation.Launcher`, `Foundation.Automation`) read-only downstream without duplicating suite installer or sandbox infrastructure.
  - Coordinates via filesystem contracts (`.hklock`, `.coexistence.json`, `.hash`, `.archive_hashes.json`) and `/app/housekeeping/` subpath proxy headers with `Mother`, `ShadowLibrary`, `Redroom`, `uStation`, `StreamEngine`, and `Greenroom`.
- **Safety / Data / Operational Boundaries:**
  - Live production installs (`%LOCALAPPDATA%\Programs\StreamItAll\Mother\Housekeeping\` or custom `--install-dir`) remain untouched during isolated unit (`APP_ISOLATED_TEST=1`) and Stage 2 sandbox (`FOUNDATION_SANDBOX_ROOT`) runs.
  - `custom` scripts and shell execution remain restricted to trusted localhost callers.

## 5. Agent Steering & Trade-Off Heuristics
When planning, building, or reviewing changes, resolve ambiguity using these priority rules:
1. **Prefer Data Safety over Throughput:** Defer or skip a locked NAS file rather than risking partial-encode corruption or stale-lock race conditions.
2. **Prefer Upstream Reuse over Custom Shims:** Delegate installer, launcher, sandbox, and future sidecar/UI primitives to the pinned `Foundation` SDK rather than maintaining parallel copies.
3. **When in Doubt:** Default to non-destructive `--dry-run` simulation, fail closed with explicit exit codes (`ExitCode = 2` / `3`), and preserve existing user `data\` and `backups\` untouched.

## 6. Conceptual Mental Model & Tone
Housekeeping feels like a calm, industrial control room with warm amber telemetry: clear queue state, honest tool readiness (`--doctor`), plain-English error guidance, and an always-visible live terminal that never hides what touched disk.

## 7. Department Ownership & Delegation (Tier 3 Project Roster)
*Public-safe project accountability table aligned to `active.state` (`projectLead`: `Stream`).*

| ID | Department | 1 Accountable Lead | Delegated Sub-Duties & Helpers |
| :--- | :--- | :--- | :--- |
| `DEP-01` | Executive Vision & Governance (`EXEC`) | Stream | Ops rollup (Nora); legal/policy compliance (Dean) |
| `DEP-02` | Project Management & Scheduling (`PM`) | Stream | Cross-project schedule & task graph (Nora); milestone scope (Tessa) |
| `DEP-03` | Research, R&D & Prior Art (`RND`) | Julian | Ecosystem parity research (Tessa); feasibility checks (Pland) |
| `DEP-04` | Product & Game Design (`DESIGN`) | Stream | Living design spec (Tessa); systems architecture (Pland) |
| `DEP-05` | World, Narrative & Copy (`NARRATIVE`) | N/A — Systems utility with technical manuals rather than fictional narrative | — |
| `DEP-06` | Visual Art & Brand (`ART`) | Milo | App icons & visual assets (Devv); taste sign-off (Stream) |
| `DEP-07` | Audio & AV Signal (`AUDIO`) | N/A — No audio synthesis or playback pipeline | — |
| `DEP-08` | UI/UX & Controls (`UX`) | Tessa | React PWA layout & CSS hints (Devv); Stage 2 UI verification (Julian); copy trim (Rowan) |
| `DEP-09` | Systems & Software Architecture (`ARCH`) | Pland | Gate 1 architecture & boundary review (Dean); prototype spikes (Devv) |
| `DEP-10` | Core Engineering & Builds (`ENG`) | Devv | Contract clarification (Pland); Gate 2 standards compliance (Dean) |
| `DEP-11` | Data, Schemas & Persistence (`DATA`) | Dean | Config & checkpoint schema design (Pland); atomic JSON/SQLite implementation (Devv) |
| `DEP-12` | Performance & Optimization (`PERF`) | Rowan | Stage 2 perf baselines (Julian); hot-path implementation (Devv) |
| `DEP-13` | Quality Assurance & Testing (`QA`) | Inspecter | Stage 2 4-Drive Sandbox E2E (Julian); isolated xUnit fixtures (Devv) |
| `DEP-14` | Security, Clean-Room & Bible Gates (`SEC_GOV`) | Dean | Static & 2-tier log sweeps (Inspecter); public-safe doc scrub (Tessa) |
| `DEP-15` | Release Engineering & Packaging (`REL`) | Devv | Release notes & changelog sync (Tessa); installer smoke checks (Inspecter) |
| `DEP-16` | Documentation & Knowledge (`DOCS`) | Tessa | Architecture & API manual accuracy (Devv); plans (Pland); task graph (Nora) |
| `DEP-17` | Website & Storefronts (`WEB_STORE`) | Tessa | GitHub Pages static site workflow (Devv); screenshots (Milo) |
| `DEP-18` | Marketing, Positioning & PR (`MKT`) | Simon | README onboarding hook & SEO positioning (Tessa); copy trim (Rowan) |
| `DEP-19` | Socials, Community & Merch (`SOC_COMM`) | Milo | Devlog voice purity (Rowan); GitHub issue triage (Inspecter) |
| `DEP-20` | Pre-Launch Analysis & Readiness (`PRE_LAUNCH`) | Nora | Parity & readiness checks (Inspecter); release policy gates (Dean) |
| `DEP-21` | Post-Launch Analysis & Live Support (`POST_LAUNCH`) | Rowan | Crash bundle & 2-tier log triage (Inspecter); patch scheduling (Nora) |
| `DEP-22` | Legal, Finance & Business Ops (`BIZ_LEGAL`) | Dean | MPL-2.0, third-party notices & SignPath policy docs (Tessa); sign-off (Stream) |

## 8. Amendment Policy
This charter guides scoping, planning, and implementation. Any conflict between a proposed feature and these boundaries must be flagged explicitly before modifying code; changing core principles or non-goals requires Stream's approval.
