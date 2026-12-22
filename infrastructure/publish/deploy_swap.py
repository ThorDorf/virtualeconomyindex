#!/usr/bin/env python3
"""Writes the lftp commands that swap new files in and, after a failed health check, put the old files back (deploy.yml).

The changed files are first uploaded to App_Data/deploy-incoming/ while the site runs. The swap then renames every
file it replaces into App_Data/deploy-previous/ and renames the new file into its place. Nothing is transferred
during the swap, and the old files stay on the server byte for byte. The restore is built from a listing of
App_Data/deploy-previous/, so it also undoes a swap that stopped halfway.

Why the server's own files and not an earlier publish output: before the outage of 2026-12-20 the server held files
that no publish output contained any more, so uploading an earlier output again would not have brought them back.

Usage (every path in the lists is relative to the site folder):
  deploy_swap.py swap CHANGED_LIST SERVER_LISTING OUTPUT_FOLDER [--sessions N]
      Writes prepare.lftp, manifest-away.lftp, swap-1.lftp to swap-N.lftp, manifest.lftp and new-files.txt, to be run
      in this order.
  deploy_swap.py restore PREVIOUS_LISTING NEW_FILES OUTPUT_FOLDER [--sessions N]
      Writes manifest-away.lftp, restore-1.lftp to restore-N.lftp and manifest.lftp, to be run in this order.
      PREVIOUS_LISTING is "find -l ." run in App_Data/deploy-previous/.

The manifest is away while files move and comes back only when all of them arrived. A swap or restore that stopped
halfway leaves no manifest, so the next deploy uploads every file.
"""

import argparse
import importlib.util
import sys
from pathlib import Path, PurePosixPath

_specification = importlib.util.spec_from_file_location("deploy_plan", Path(__file__).resolve().parent / "deploy_plan.py")
deploy_plan = importlib.util.module_from_spec(_specification)
_specification.loader.exec_module(deploy_plan)

INCOMING_FOLDER = "App_Data/deploy-incoming"
PREVIOUS_FOLDER = "App_Data/deploy-previous"
MANIFEST = "App_Data/deploy-manifest.txt"


class SwapError(Exception):
    """A problem that must stop the deploy before a file of the site is touched."""


def quote(path):
    """Quotes one path for lftp."""
    if any(ord(character) < 32 for character in path):
        raise SwapError(f"The file name {path!r} contains a control character.")
    return '"' + path.replace("\\", "\\\\").replace('"', '\\"') + '"'


def read_lines(path):
    return [line for line in path.read_text(encoding="utf-8").splitlines() if line]


def folders_of(paths):
    """The folders that hold the paths, without the site folder itself."""
    return sorted({str(PurePosixPath(path).parent) for path in paths} - {"."})


def make_folders(folders):
    return [f"mkdir -p -f {quote(folder)}" for folder in folders]


def write_sessions(output_folder, name, command_groups, sessions):
    """Spreads the groups over the sessions; the commands of one group stay together and in order."""
    for index in range(sessions):
        commands = [command for group in command_groups[index::sessions] for command in group]
        write_commands(output_folder / f"{name}-{index + 1}.lftp", commands)


def write_commands(path, commands):
    path.write_text("".join(f"{command}\n" for command in commands), encoding="utf-8")


def swap(changed, server_files, output_folder, sessions):
    """Writes the prepare, swap and manifest commands, and the list of files the server did not have."""
    # The server runs Windows: names that differ only in case are the same file.
    names_on_server = {name.casefold(): name for name in server_files}

    def replace(path):
        incoming = f"mv {quote(f'{INCOMING_FOLDER}/{path}')} {quote(path)}"
        current = names_on_server.get(path.casefold())
        if current is None:
            return [incoming]
        return [f"mv {quote(current)} {quote(f'{PREVIOUS_FOLDER}/{current}')}", incoming]

    has_manifest = MANIFEST.casefold() in names_on_server
    replaced = [names_on_server[path.casefold()] for path in changed if path.casefold() in names_on_server]
    new_files = [path for path in changed if path.casefold() not in names_on_server]

    write_commands(output_folder / "prepare.lftp", [
        f"rm -r -f {quote(INCOMING_FOLDER)}",
        f"rm -r -f {quote(PREVIOUS_FOLDER)}",
        *make_folders([f"{INCOMING_FOLDER}/App_Data", f"{PREVIOUS_FOLDER}/App_Data"]),
        *make_folders(f"{PREVIOUS_FOLDER}/{folder}" for folder in folders_of(replaced)),
        *make_folders(folders_of(new_files)),
    ])
    write_sessions(output_folder, "swap", [replace(path) for path in changed], sessions)
    write_commands(output_folder / "manifest-away.lftp",
                   [f"mv {quote(MANIFEST)} {quote(f'{PREVIOUS_FOLDER}/{MANIFEST}')}"] if has_manifest else [])
    write_commands(output_folder / "manifest.lftp", [f"mv {quote(f'{INCOMING_FOLDER}/{MANIFEST}')} {quote(MANIFEST)}"])
    (output_folder / "new-files.txt").write_text("".join(f"{path}\n" for path in new_files), encoding="utf-8")


def restore(previous_files, new_files, output_folder, sessions):
    """Writes the commands that delete what the swap added and rename every kept file back into its place."""
    def put_back(path):
        return [f"rm -f {quote(path)}", f"mv {quote(f'{PREVIOUS_FOLDER}/{path}')} {quote(path)}"]

    groups = [put_back(path) for path in sorted(previous_files) if path != MANIFEST]
    groups += [[f"rm -f {quote(path)}"] for path in new_files]
    write_commands(output_folder / "manifest-away.lftp", [f"rm -f {quote(MANIFEST)}"])
    write_sessions(output_folder, "restore", groups, sessions)
    write_commands(output_folder / "manifest.lftp", put_back(MANIFEST) if MANIFEST in previous_files else [])


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    swap_parser = commands.add_parser("swap")
    swap_parser.add_argument("changed_list", type=Path)
    swap_parser.add_argument("server_listing", type=Path)
    restore_parser = commands.add_parser("restore")
    restore_parser.add_argument("previous_listing", type=Path)
    restore_parser.add_argument("new_files", type=Path)
    for command_parser in (swap_parser, restore_parser):
        command_parser.add_argument("output_folder", type=Path)
        command_parser.add_argument("--sessions", type=int, default=4)
    options = parser.parse_args(arguments)
    options.output_folder.mkdir(parents=True, exist_ok=True)

    try:
        if options.command == "swap":
            server_files = deploy_plan.read_server_listing(options.server_listing)
            if server_files is None:
                raise SwapError("The server could not be listed, so the files to keep are unknown. Nothing was changed.")
            swap(read_lines(options.changed_list), server_files, options.output_folder, options.sessions)
        else:
            previous_files = deploy_plan.read_server_listing(options.previous_listing) or {}
            new_files = read_lines(options.new_files)
            restore(previous_files, new_files, options.output_folder, options.sessions)
            print(f"{len(previous_files)} files go back, {len(new_files)} added files are deleted.")
    except SwapError as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
