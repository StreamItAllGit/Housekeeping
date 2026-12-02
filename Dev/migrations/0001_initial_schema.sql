-- Housekeeping v0.3.0 Initial SQLite WAL Schema (data\housekeeping.db)
-- Standard 10 & Standard 18 compliant: zero BEGIN/COMMIT statements (transaction managed by migration runner via PRAGMA user_version = 1).

CREATE TABLE IF NOT EXISTS quarantine_entries (
    id TEXT PRIMARY KEY NOT NULL,
    app_id TEXT NOT NULL DEFAULT 'housekeeping',
    original_file_path TEXT NOT NULL,
    quarantined_file_name TEXT NOT NULL,
    quarantine_path TEXT,
    file_size_bytes INTEGER NOT NULL DEFAULT 0,
    sha256_hex TEXT,
    reason TEXT,
    is_restored INTEGER NOT NULL DEFAULT 0 CHECK (is_restored IN (0, 1)),
    deleted_at_utc TEXT NOT NULL,
    expires_at_utc TEXT NOT NULL,
    restored_at_utc TEXT,
    metadata_json TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(metadata_json)),
    schema_version INTEGER NOT NULL DEFAULT 1,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_quarantine_entries_expires
    ON quarantine_entries (is_restored, expires_at_utc);

CREATE INDEX IF NOT EXISTS idx_quarantine_entries_deleted
    ON quarantine_entries (deleted_at_utc DESC);

CREATE TABLE IF NOT EXISTS run_history (
    id TEXT PRIMARY KEY NOT NULL,
    trigger_source TEXT NOT NULL DEFAULT 'manual',
    name TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'completed',
    processed_item_count INTEGER NOT NULL DEFAULT 0,
    skipped_item_count INTEGER NOT NULL DEFAULT 0,
    error_count INTEGER NOT NULL DEFAULT 0,
    duration_ms INTEGER NOT NULL DEFAULT 0,
    file_path TEXT NOT NULL DEFAULT '',
    started_at_utc TEXT NOT NULL,
    completed_at_utc TEXT,
    metadata_json TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(metadata_json)),
    schema_version INTEGER NOT NULL DEFAULT 1,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_run_history_started
    ON run_history (started_at_utc DESC);

CREATE TABLE IF NOT EXISTS compliance_reports (
    id TEXT PRIMARY KEY NOT NULL,
    name TEXT NOT NULL DEFAULT '',
    file_name TEXT NOT NULL,
    file_path TEXT NOT NULL,
    is_directory INTEGER NOT NULL DEFAULT 0 CHECK (is_directory IN (0, 1)),
    severity TEXT NOT NULL DEFAULT 'warning',
    status TEXT NOT NULL DEFAULT 'open',
    summary_code TEXT NOT NULL DEFAULT 'CLEAN',
    description TEXT,
    issue_count INTEGER NOT NULL DEFAULT 0,
    extra_deletable_count INTEGER NOT NULL DEFAULT 0,
    first_detected_at_utc TEXT NOT NULL,
    last_evaluated_at_utc TEXT NOT NULL,
    metadata_json TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(metadata_json)),
    schema_version INTEGER NOT NULL DEFAULT 1,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_compliance_reports_status_severity
    ON compliance_reports (status, severity, last_evaluated_at_utc DESC);
