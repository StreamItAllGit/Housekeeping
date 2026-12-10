# @module: Housekeeping.Scripts.stage2_dual_installer
# @purpose: Stage 2 sandbox checks for the shipped dual installers: Offline Setup --verify, v<prev> -> v<cur> in-place upgrade with data preservation, and Online Setup download over a sandbox-only loopback mirror (pinned SHA-256 pass + tampered mirror fail-closed).
# @depends-on: functools, http.server, json, shutil, threading, pathlib, typing
# @exports: run_dual_installer_checks

from __future__ import annotations

import functools
import http.server
import json
import shutil
import threading
from collections.abc import Callable
from pathlib import Path
from typing import Any

RunBounded = Callable[[list[str], dict[str, str], Path, str, int], tuple[int, str, str]]


class _QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, format: str, *args: Any) -> None:
        return


def _serve_directory(root: Path) -> tuple[http.server.ThreadingHTTPServer, str]:
    handler = functools.partial(_QuietHandler, directory=str(root))
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server, f"http://127.0.0.1:{server.server_address[1]}"


def _silent_args(install_dir: Path, data_dir: Path, logs_dir: Path) -> list[str]:
    return [
        "--silent",
        "--no-shortcuts",
        "--no-launch",
        "--profile",
        "full",
        "--install-dir",
        str(install_dir),
        "--data-dir",
        str(data_dir),
        "--log-dir",
        str(logs_dir),
    ]


def _upgrade_from_previous(
    prev_setup: Path | None,
    offline: Path,
    work: Path,
    env: dict[str, str],
    logs: Path,
    run: RunBounded,
) -> dict[str, Any]:
    if prev_setup is None or not prev_setup.is_file():
        return {"skipped": "no prior shipped setup on disk"}
    target, data = work / "upgrade_inst", work / "upgrade_setup_data"
    rc_prev, _, err_prev = run(
        [str(prev_setup), *_silent_args(target, data, logs)],
        env,
        logs,
        "upgrade_prev_install",
        240,
    )
    assert rc_prev == 0 and (target / "Housekeeping.exe").is_file(), err_prev
    marker = target / "data" / "stage2_user_marker.json"
    marker.parent.mkdir(parents=True, exist_ok=True)
    marker.write_text(json.dumps({"keep": True}), encoding="utf-8")
    rc_up, _, err_up = run(
        [str(offline), *_silent_args(target, data, logs)],
        env,
        logs,
        "upgrade_offline_install",
        240,
    )
    assert rc_up == 0, err_up
    assert marker.is_file(), "Upgrade wiped user data under data\\"
    return {
        "previousSetup": prev_setup.name,
        "upgradeExitCode": rc_up,
        "userDataPreserved": True,
    }


def run_dual_installer_checks(
    rel_dir: Path,
    version: str,
    prev_setup: Path | None,
    work: Path,
    env: dict[str, str],
    logs: Path,
    run: RunBounded,
) -> dict[str, Any]:
    online = rel_dir / f"Housekeeping-Setup-v{version}-win-x64.exe"
    offline = rel_dir / f"Housekeeping-Offline-Setup-v{version}-win-x64.exe"
    portable = rel_dir / f"Housekeeping-v{version}-win-x64-Portable.zip"
    assert online.is_file() and offline.is_file() and portable.is_file(), (
        f"Dual-installer bundle incomplete in {rel_dir}"
    )
    work.mkdir(parents=True, exist_ok=True)

    rc_verify, _, err_verify = run(
        [str(offline), "--verify"], env, logs, "offline_verify", 120
    )
    assert rc_verify == 0, err_verify
    upgrade = _upgrade_from_previous(prev_setup, offline, work, env, logs, run)

    mirror = work / "mirror"
    good, bad = mirror / f"v{version}", mirror / "tampered"
    good.mkdir(parents=True, exist_ok=True)
    bad.mkdir(parents=True, exist_ok=True)
    shutil.copy2(portable, good / portable.name)
    (bad / portable.name).write_bytes(b"TAMPERED-PORTABLE-ZIP")
    server, base = _serve_directory(mirror)
    try:
        ok_dir, bad_dir = work / "online_inst", work / "online_tampered"
        rc_on, _, err_on = run(
            [
                str(online),
                *_silent_args(ok_dir, work / "online_data", logs),
                "--payload-url",
                f"{base}/v{version}",
            ],
            env,
            logs,
            "online_install",
            300,
        )
        assert rc_on == 0 and (ok_dir / "Housekeeping.exe").is_file(), err_on
        rc_bad, _, _ = run(
            [
                str(online),
                *_silent_args(bad_dir, work / "online_bad_data", logs),
                "--payload-url",
                f"{base}/tampered",
            ],
            env,
            logs,
            "online_tampered",
            300,
        )
        assert rc_bad != 0 and not (bad_dir / "Housekeeping.exe").is_file(), (
            "Online Setup accepted a tampered Portable.zip"
        )
    finally:
        server.shutdown()
        server.server_close()

    return {
        "offlineVerifyExitCode": rc_verify,
        "onlineInstallExitCode": rc_on,
        "onlineTamperedExitCode": rc_bad,
        "upgrade": upgrade,
    }
