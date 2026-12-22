#!/usr/bin/env bash
# Runs the lftp commands of each given file in the site folder, one FTP session per file, all sessions at once.
# Fails when a command in any session fails. Used by .github/workflows/deploy.yml.
#
# Usage: lftp_session.sh COMMAND_FILE...
# Reads FTP_HOST, FTP_USER, SITE_FOLDER and LFTP_PASSWORD (the password is never on a command line). Explicit FTP over
# TLS is forced and the certificate is verified. FTP_REQUIRE_TLS=false exists for the test against a local server.
set -euo pipefail

require_tls="${FTP_REQUIRE_TLS:-true}"

run_session() {
  {
    cat <<LFTP_COMMANDS
set cmd:fail-exit true
set ftp:ssl-force $require_tls
set ftp:ssl-allow $require_tls
set ftp:ssl-protect-data true
set ftp:ssl-protect-list true
set ssl:verify-certificate true
set ftp:passive-mode true
set net:max-retries 2
set net:timeout 30
open --user "$FTP_USER" --env-password "ftp://$FTP_HOST"
cd "$SITE_FOLDER"
LFTP_COMMANDS
    cat "$1"
  } | lftp
}

session_processes=()
for command_file in "$@"; do
  if [ -s "$command_file" ]; then
    run_session "$command_file" &
    session_processes+=("$!")
  fi
done

result=0
for session_process in "${session_processes[@]}"; do
  wait "$session_process" || result=1
done
exit "$result"
