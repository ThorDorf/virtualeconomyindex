#!/usr/bin/env python3
"""Plans an upload that sends only the files that changed since the last deploy (deploy.yml).

The previous deploy left a manifest on the server: one line per file, "<sha256> <relative path>". This script hashes
the new publish folder, writes the new manifest, and lists the files whose hash is new or different. It never lists a
file for deletion: the upload has never deleted files on the server.

The site must go offline (app_offline.htm) only when a changed file is not under content/ or wwwroot/: IIS locks the
application's binaries while it runs, while content and static files can be replaced under a running application.

The manifest can be wrong when a file on the server was removed or replaced by something else than this workflow, so
the server's real file list is checked too: --server-differences takes the output of
`lftp mirror --reverse --dry-run --ignore-time` (one "get ... file:<local path>" line per file that is missing on the
server or has another size there), and every file it names is uploaded as well.

Usage:
  deploy_plan.py PUBLISH_FOLDER NEW_MANIFEST CHANGED_LIST [--previous-manifest PATH] [--server-differences PATH]
Prints "changed-count=N" and "offline-needed=true|false" lines for $GITHUB_OUTPUT. Without a readable previous manifest
every file counts as changed.
"""

import argparse
import hashlib
import sys
import urllib.parse
from pathlib import Path

# Files under these folders can change while the application runs.
NO_OFFLINE_PREFIXES = ("content/", "wwwroot/")

# The manifest itself lives here on the server; App_Data/ is never uploaded or hashed.
EXCLUDED_PREFIXES = ("App_Data/",)


def hash_folder(folder):
    """Maps every file's relative path (forward slashes) to its sha256, skipping excluded folders."""
    hashes = {}
    for path in sorted(folder.rglob("*")):
        if not path.is_file():
            continue
        relative = path.relative_to(folder).as_posix()
        if relative.startswith(EXCLUDED_PREFIXES):
            continue
        digest = hashlib.sha256()
        with path.open("rb") as stream:
            for block in iter(lambda: stream.read(1024 * 1024), b""):
                digest.update(block)
        hashes[relative] = digest.hexdigest()
    return hashes


def read_manifest(path):
    """Reads "<sha256> <relative path>" lines. A missing or unreadable manifest gives an empty map."""
    if path is None or not path.is_file():
        return {}
    hashes = {}
    for line in path.read_text(encoding="utf-8").splitlines():
        parts = line.split(" ", 1)
        if len(parts) == 2 and len(parts[0]) == 64:
            hashes[parts[1]] = parts[0]
    return hashes


def write_manifest(path, hashes):
    path.write_text("".join(f"{digest} {relative}\n" for relative, digest in sorted(hashes.items())), encoding="utf-8")


def read_server_differences(path, publish_folder):
    """Relative paths of the files the dry-run mirror would send: missing on the server or of another size there."""
    if path is None or not path.is_file():
        return set()
    root = publish_folder.resolve().as_posix().rstrip("/") + "/"
    relatives = set()
    for line in path.read_text(encoding="utf-8").splitlines():
        marker = line.find("file:")
        if not line.startswith("get") or marker < 0:
            continue
        local = urllib.parse.unquote(line[marker + len("file:"):].strip())
        if local.startswith(root):
            relatives.add(local[len(root):])
    return relatives


def changed_files(new_hashes, previous_hashes):
    return [relative for relative, digest in sorted(new_hashes.items()) if previous_hashes.get(relative) != digest]


def offline_needed(changed):
    return any(not relative.startswith(NO_OFFLINE_PREFIXES) for relative in changed)


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("publish_folder", type=Path)
    parser.add_argument("new_manifest", type=Path)
    parser.add_argument("changed_list", type=Path)
    parser.add_argument("--previous-manifest", type=Path)
    parser.add_argument("--server-differences", type=Path)
    options = parser.parse_args(arguments)

    new_hashes = hash_folder(options.publish_folder)
    previous_hashes = read_manifest(options.previous_manifest)
    changed = changed_files(new_hashes, previous_hashes)
    server_differences = read_server_differences(options.server_differences, options.publish_folder)
    missing_from_manifest = sorted(relative for relative in server_differences if relative in new_hashes and relative not in changed)
    if missing_from_manifest:
        print(f"{len(missing_from_manifest)} files are missing on the server or differ in size there, though the manifest says they were uploaded:", file=sys.stderr)
        for relative in missing_from_manifest:
            print(f"  {relative}", file=sys.stderr)
    changed = sorted(set(changed) | set(missing_from_manifest))

    write_manifest(options.new_manifest, new_hashes)
    options.changed_list.write_text("".join(f"{relative}\n" for relative in changed), encoding="utf-8")

    if not previous_hashes:
        print("No previous manifest: every file is uploaded.", file=sys.stderr)
    print(f"{len(changed)} of {len(new_hashes)} files changed since the last deploy.", file=sys.stderr)
    for relative in changed[:50]:
        print(f"  {relative}", file=sys.stderr)
    if len(changed) > 50:
        print(f"  ... and {len(changed) - 50} more", file=sys.stderr)
    print(f"changed-count={len(changed)}")
    print(f"offline-needed={'true' if offline_needed(changed) else 'false'}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
