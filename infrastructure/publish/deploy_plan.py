#!/usr/bin/env python3
"""Plans an upload that sends only the files that changed since the last deploy (deploy.yml).

The previous deploy left a manifest on the server: one line per file, "<sha256> <relative path>". This script hashes
the new publish folder, writes the new manifest, and lists the files whose hash is new or different. It never lists a
file for deletion: the upload has never deleted files on the server.

A manifest only says what the last deploy meant to upload. With --server-listing (the output of lftp "find -l ." run in
the site folder) a file that is missing on the server, or whose size there differs from the publish folder, is listed
as changed too, so a file lost or cut short on the server is uploaded again (500.30 of 2026-12-20: the runtime could
not load Microsoft.Win32.Registry although the manifest listed it).

The site must go offline (app_offline.htm) only when a changed file is not under content/ or wwwroot/: IIS locks the
application's binaries while it runs, while content and static files can be replaced under a running application.

Usage:
  deploy_plan.py PUBLISH_FOLDER NEW_MANIFEST CHANGED_LIST [--previous-manifest PATH] [--server-listing PATH]
Prints "changed-count=N" and "offline-needed=true|false" lines for $GITHUB_OUTPUT. Without a readable previous manifest
every file counts as changed.
"""

import argparse
import hashlib
import re
import sys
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


# One line of lftp "find -l": permissions, owner/group (may be blank), size, date and time, then "./<relative path>".
LISTING_LINE = re.compile(r"^(?P<permissions>\S+)\s.*?(?P<size>\d+)\s+\d{4}-\d{2}-\d{2}(?: \d{2}:\d{2}(?::\d{2})?)?\s+\./(?P<path>.+)$")


def read_server_listing(path):
    """Maps every file of an lftp "find -l ." listing to its size. A missing or empty listing gives None (unknown)."""
    if path is None or not path.is_file():
        return None
    sizes = {}
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        match = LISTING_LINE.match(line.strip())
        if match is None or match.group("permissions").startswith("d") or match.group("path").endswith("/"):
            continue
        sizes[match.group("path")] = int(match.group("size"))
    return sizes or None


def files_wrong_on_server(publish_folder, new_hashes, server_sizes):
    """The files of the publish folder that the server lacks, or holds with another size."""
    if server_sizes is None:
        return []
    wrong = []
    for relative in sorted(new_hashes):
        local_size = (publish_folder / relative).stat().st_size
        if server_sizes.get(relative) != local_size:
            wrong.append(relative)
    return wrong


def write_manifest(path, hashes):
    path.write_text("".join(f"{digest} {relative}\n" for relative, digest in sorted(hashes.items())), encoding="utf-8")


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
    parser.add_argument("--server-listing", type=Path)
    options = parser.parse_args(arguments)

    new_hashes = hash_folder(options.publish_folder)
    previous_hashes = read_manifest(options.previous_manifest)
    changed = changed_files(new_hashes, previous_hashes)
    server_sizes = read_server_listing(options.server_listing)
    wrong_on_server = [relative for relative in files_wrong_on_server(options.publish_folder, new_hashes, server_sizes)
                       if relative not in changed] if previous_hashes else []
    changed = sorted(set(changed) | set(wrong_on_server))

    write_manifest(options.new_manifest, new_hashes)
    options.changed_list.write_text("".join(f"{relative}\n" for relative in changed), encoding="utf-8")

    if not previous_hashes:
        print("No previous manifest: every file is uploaded.", file=sys.stderr)
    if server_sizes is None:
        print("No listing of the server: files missing there are not detected.", file=sys.stderr)
    elif wrong_on_server:
        print(f"{len(wrong_on_server)} unchanged files are missing on the server or differ in size there:", file=sys.stderr)
        for relative in wrong_on_server[:50]:
            print(f"  {relative}", file=sys.stderr)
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
