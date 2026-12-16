#!/usr/bin/env python3
"""Fail a pull request that changes a file outside its task's owned paths.

The branch names the task: task/<code>-<number>-<name>, for example
task/FND-023-pull-request-workflow. The task's "Owned paths" and "Locks" fields are read
from docs/tasks/<CODE>-*.md at the base ref, so a pull request cannot widen its own
permissions by editing its task file. Branches starting with dependabot/ or planning/ are
skipped.

Rules (docs/tasks/FND-foundation.md, task FND-023):
  - A changed file must be inside an owned path. A path ending with / is a folder and
    covers everything under it; * matches with fnmatch; any other path is one file.
  - Always allowed: docs/tasks/done/<TASK-ID>.md and any packages.lock.json.
  - Directory.Packages.props needs the lock "packages"; a new file under Data/Migrations/
    needs "schema"; anything under .github/workflows/ needs "infrastructure".
  - The completion note docs/tasks/done/<TASK-ID>.md must be present.

Usage, from anywhere inside the repository:
  check_owned_paths.py --branch task/FND-023-pull-request-workflow --base origin/main
  check_owned_paths.py --branch ... --base ... --changed-file README.md --changed-file ...

Without --changed-file the changed files are those of `git diff <base>...HEAD`. With
--changed-file (repeatable, used by the tests) only the given files are checked and the
completion note counts as present when it is one of them.

Prints each offending path and exits with 1; exits with 0 when every change is allowed.
Standard library only.
"""
import argparse
import fnmatch
import os
import re
import subprocess
import sys

SKIPPED_BRANCH_PREFIXES = ("dependabot/", "planning/")
TASK_BRANCH = re.compile(r"^task/([A-Za-z]{3})-(\d{3})-(.+)$")
TASK_FILES_FOLDER = "docs/tasks/"
COMPLETION_NOTES_FOLDER = "docs/tasks/done/"
ALWAYS_ALLOWED_FILE_NAMES = ("packages.lock.json",)
PACKAGES_FILE_NAME = "Directory.Packages.props"
MIGRATIONS_FOLDER = re.compile(r"(^|/)([^/]*\.)?Data/Migrations/")
WORKFLOWS_FOLDER = ".github/workflows/"
PACKAGES_LOCK = "packages"
SCHEMA_LOCK = "schema"
INFRASTRUCTURE_LOCK = "infrastructure"


class CheckError(Exception):
    """A problem that stops the check before any path is compared."""


def run_git(repository_root, *arguments):
    result = subprocess.run(
        ["git", "-C", repository_root, *arguments],
        capture_output=True,
        text=True,
        encoding="utf-8",
    )
    if result.returncode != 0:
        raise CheckError("git %s failed: %s" % (" ".join(arguments), result.stderr.strip()))
    return result.stdout


def exists_at(repository_root, reference, path):
    result = subprocess.run(
        ["git", "-C", repository_root, "cat-file", "-e", "%s:%s" % (reference, path)],
        capture_output=True,
    )
    return result.returncode == 0


def find_repository_root():
    result = subprocess.run(
        ["git", "rev-parse", "--show-toplevel"], capture_output=True, text=True, encoding="utf-8"
    )
    if result.returncode != 0:
        raise CheckError("not inside a git repository: %s" % result.stderr.strip())
    return result.stdout.strip()


def task_identifier_from_branch(branch):
    """Returns the task identifier, None for a skipped branch, or raises CheckError."""
    if branch.startswith(SKIPPED_BRANCH_PREFIXES):
        return None
    match = TASK_BRANCH.match(branch)
    if match is None:
        raise CheckError(
            "branch '%s' does not match task/<code>-<number>-<name> "
            "(for example task/FND-023-pull-request-workflow)" % branch
        )
    return "%s-%s" % (match.group(1).upper(), match.group(2))


def read_task_fields(repository_root, base, task_identifier):
    """Returns (owned paths, locks) of the task, read from its workstream file at the base ref."""
    code = task_identifier.split("-")[0]
    listing = run_git(repository_root, "ls-tree", "--name-only", base, TASK_FILES_FOLDER)
    candidates = [
        path
        for path in listing.splitlines()
        if os.path.basename(path).startswith(code + "-") and path.endswith(".md")
    ]
    heading = re.compile(r"(?m)^### %s (.+)$" % re.escape(task_identifier))
    for path in sorted(candidates):
        text = run_git(repository_root, "show", "%s:%s" % (base, path))
        match = heading.search(text)
        if match is None:
            continue
        next_heading = re.compile(r"(?m)^#{1,3} ").search(text, match.end())
        body = text[match.end(): next_heading.start() if next_heading else len(text)]
        owned_paths_field = read_field(body, "Owned paths", task_identifier)
        locks_field = read_field(body, "Locks", task_identifier)
        return parse_owned_paths(owned_paths_field), parse_locks(locks_field)
    raise CheckError(
        "task %s was not found in %s%s-*.md at %s" % (task_identifier, TASK_FILES_FOLDER, code, base)
    )


def read_field(body, name, task_identifier):
    match = re.search(r"(?m)^- %s: (.*)$" % re.escape(name), body)
    if match is None:
        raise CheckError("task %s has no '%s' field" % (task_identifier, name))
    return match.group(1).strip()


def parse_owned_paths(value):
    if value.lower().startswith("none"):
        return []
    return re.findall(r"`([^`]+)`", value)


def parse_locks(value):
    return {part.strip().lower() for part in value.split(",") if part.strip() and part.strip().lower() != "none"}


def is_owned(path, owned_paths):
    for owned in owned_paths:
        if owned.endswith("/"):
            if "*" in owned or "?" in owned or "[" in owned:
                if fnmatch.fnmatchcase(path, owned + "*"):
                    return True
            elif path.startswith(owned):
                return True
        elif "*" in owned or "?" in owned or "[" in owned:
            if fnmatch.fnmatchcase(path, owned):
                return True
        elif path == owned:
            return True
    return False


def changed_files_from_git(repository_root, base):
    output = run_git(repository_root, "diff", "--name-only", "--no-renames", "%s...HEAD" % base)
    return [line for line in output.splitlines() if line]


def find_offences(repository_root, base, task_identifier, owned_paths, locks, changed_files):
    """Returns a list of (path, reason)."""
    completion_note = COMPLETION_NOTES_FOLDER + task_identifier + ".md"
    offences = []
    for path in changed_files:
        file_name = os.path.basename(path)
        allowed = path == completion_note or file_name in ALWAYS_ALLOWED_FILE_NAMES or is_owned(path, owned_paths)
        if not allowed:
            offences.append((path, "outside the owned paths of %s" % task_identifier))
        if file_name == PACKAGES_FILE_NAME and PACKAGES_LOCK not in locks:
            offences.append((path, "needs the lock '%s'" % PACKAGES_LOCK))
        if (
            MIGRATIONS_FOLDER.search(path)
            and SCHEMA_LOCK not in locks
            and not exists_at(repository_root, base, path)
        ):
            offences.append((path, "is a new migration file and needs the lock '%s'" % SCHEMA_LOCK))
        if path.startswith(WORKFLOWS_FOLDER) and INFRASTRUCTURE_LOCK not in locks:
            offences.append((path, "needs the lock '%s'" % INFRASTRUCTURE_LOCK))
    return offences


def completion_note_present(repository_root, task_identifier, changed_files, given_explicitly):
    completion_note = COMPLETION_NOTES_FOLDER + task_identifier + ".md"
    if given_explicitly:
        return completion_note in changed_files
    return exists_at(repository_root, "HEAD", completion_note)


def main(arguments=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--branch", required=True, help="head branch of the pull request")
    parser.add_argument("--base", required=True, help="git ref of the base, for example origin/main")
    parser.add_argument(
        "--changed-file",
        action="append",
        default=[],
        help="a changed file, repeatable; replaces the git diff (for tests)",
    )
    options = parser.parse_args(arguments)

    try:
        task_identifier = task_identifier_from_branch(options.branch)
        if task_identifier is None:
            print("Branch '%s' is skipped by the owned-path check." % options.branch)
            return 0
        repository_root = find_repository_root()
        owned_paths, locks = read_task_fields(repository_root, options.base, task_identifier)
        given_explicitly = bool(options.changed_file)
        changed_files = options.changed_file if given_explicitly else changed_files_from_git(repository_root, options.base)
    except CheckError as error:
        print("Owned-path check failed: %s" % error)
        return 1

    offences = find_offences(repository_root, options.base, task_identifier, owned_paths, locks, changed_files)
    completion_note = COMPLETION_NOTES_FOLDER + task_identifier + ".md"
    if not completion_note_present(repository_root, task_identifier, changed_files, given_explicitly):
        offences.append((completion_note, "the completion note is missing"))

    print("Task %s; locks: %s; %d changed files." % (task_identifier, ", ".join(sorted(locks)) or "none", len(changed_files)))
    if offences:
        for path, reason in offences:
            print("OFFENDING %s: %s" % (path, reason))
        return 1
    print("Every changed file is inside the owned paths of %s." % task_identifier)
    return 0


if __name__ == "__main__":
    sys.exit(main())
