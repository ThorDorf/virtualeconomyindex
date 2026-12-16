#!/usr/bin/env python3
"""Planning tool for the task backlog. Run from the repository root.

  python3 docs/tasks/tools/task_index.py check   verify format, dependencies and path collisions
  python3 docs/tasks/tools/task_index.py index   rewrite docs/tasks/index.md
  python3 docs/tasks/tools/task_index.py ready   list tasks that can start now (all dependencies done)
  python3 docs/tasks/tools/task_index.py ready --phase 1 --limit 8
                                                 a batch of ready tasks that are safe to run together

A task is done when docs/tasks/done/<TASK-ID>.md exists.
"""
import collections
import glob
import os
import re
import sys

FIELDS = ["Phase", "Size", "Model", "Provides", "Depends on", "Locks", "Owned paths", "Read first"]
TASK_HEADING = re.compile(r"(?m)^### ([A-Z]{3}-\d{3}) (.+)$")
TASK_IDENTIFIER = re.compile(r"[A-Z]{3}-\d{3}")


def split_list(value):
    if not value or value.strip().lower().startswith("none"):
        return []
    value = re.sub(r"\([^)]*\)", "", value)
    return [part.strip().strip("`.") for part in value.split(",") if part.strip()]


def load_tasks():
    tasks = {}
    problems = []
    for path in sorted(glob.glob("docs/tasks/[A-Z][A-Z][A-Z]-*.md")):
        parts = TASK_HEADING.split(open(path, encoding="utf-8").read())
        for position in range(1, len(parts), 3):
            identifier, title, body = parts[position], parts[position + 1].strip(), parts[position + 2]
            task = {"identifier": identifier, "title": title, "file": os.path.basename(path)}
            for field in FIELDS:
                match = re.search(r"(?m)^- %s: (.*)$" % re.escape(field), body)
                task[field] = match.group(1).strip() if match else None
                if match is None:
                    problems.append("%s: field '%s' is missing" % (identifier, field))
            if identifier in tasks:
                problems.append("%s: identifier used twice" % identifier)
            tasks[identifier] = task
    providers = collections.defaultdict(list)
    for task in tasks.values():
        for capability in split_list(task["Provides"]):
            providers[capability].append(task["identifier"])
    for task in tasks.values():
        task["dependencies"] = []
        for name in split_list(task["Depends on"]):
            if TASK_IDENTIFIER.fullmatch(name):
                if name in tasks:
                    task["dependencies"].append(name)
                else:
                    problems.append("%s: depends on unknown task %s" % (task["identifier"], name))
            elif name in providers:
                task["dependencies"].extend(providers[name])
            else:
                problems.append("%s: nothing provides %s" % (task["identifier"], name))
        task["paths"] = [p for p in re.findall(r"`([^`]+)`", task["Owned paths"] or "") if "/" in p or "." in p]
        task["locks"] = set(split_list(task["Locks"]))
    return tasks, problems


def ancestors_of(tasks):
    cache = {}

    def visit(identifier, stack):
        if identifier in cache:
            return cache[identifier]
        if identifier in stack:
            raise SystemExit("Dependency cycle through " + identifier)
        found = set()
        for dependency in tasks[identifier]["dependencies"]:
            found.add(dependency)
            found |= visit(dependency, stack + (identifier,))
        cache[identifier] = found
        return found

    for identifier in tasks:
        visit(identifier, ())
    return cache


def paths_collide(first, second):
    for a in first:
        for b in second:
            if a == b or (a.endswith("/") and b.startswith(a)) or (b.endswith("/") and a.startswith(b)):
                return True
    return False


def waves_of(tasks):
    wave = {}

    def depth(identifier):
        if identifier not in wave:
            wave[identifier] = 1 + max([depth(d) for d in tasks[identifier]["dependencies"]], default=0)
        return wave[identifier]

    for identifier in tasks:
        depth(identifier)
    return wave


def command_check(tasks, problems):
    ancestors = ancestors_of(tasks)
    identifiers = sorted(tasks)
    for index, first in enumerate(identifiers):
        for second in identifiers[index + 1:]:
            a, b = tasks[first], tasks[second]
            if first in ancestors[second] or second in ancestors[first]:
                continue
            if a["locks"] & b["locks"]:
                continue
            if "recurring" in (a["title"] + b["title"]).lower() or "CNT-066" in (first, second):
                continue
            if paths_collide(a["paths"], b["paths"]):
                problems.append("%s and %s can run together but own the same path" % (first, second))
    for problem in problems:
        print(problem)
    print("%d tasks, %d problems" % (len(tasks), len(problems)))
    return 1 if problems else 0


def command_index(tasks):
    wave = waves_of(tasks)
    lines = ["# Task index", "",
             "Generated by `python3 docs/tasks/tools/task_index.py index`. Do not edit by hand.", "",
             "The wave of a task is one more than the highest wave among its dependencies. Tasks in the same wave never depend on each other. "
             "Waves are a reading aid; what may actually start is decided by `task_index.py ready`, which also respects locks and owned paths.", ""]
    by_stream = collections.Counter(t["identifier"][:3] for t in tasks.values())
    by_phase = collections.Counter(t["Phase"] for t in tasks.values())
    by_model = collections.Counter(t["Model"] for t in tasks.values())
    lines += ["Totals: %d tasks. By workstream: %s. By phase: %s. By model: %s." % (
        len(tasks),
        ", ".join("%s %d" % item for item in sorted(by_stream.items())),
        ", ".join("phase %s: %d" % item for item in sorted(by_phase.items())),
        ", ".join("%s %d" % item for item in sorted(by_model.items()))), ""]
    lines += ["| Wave | Task | Title | Phase | Size | Model | Locks | Depends on (tasks) |", "|---|---|---|---|---|---|---|---|"]
    for identifier in sorted(tasks, key=lambda i: (wave[i], i)):
        task = tasks[identifier]
        dependencies = ", ".join(sorted(set(task["dependencies"]))) or "none"
        lines.append("| %d | [%s](%s) | %s | %s | %s | %s | %s | %s |" % (
            wave[identifier], identifier, task["file"], task["title"].replace("|", "/"), task["Phase"], task["Size"],
            task["Model"], task["Locks"], dependencies))
    open("docs/tasks/index.md", "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("Wrote docs/tasks/index.md with %d tasks in %d waves" % (len(tasks), max(wave.values())))


def command_ready(tasks, arguments):
    phase = arguments[arguments.index("--phase") + 1] if "--phase" in arguments else None
    limit = int(arguments[arguments.index("--limit") + 1]) if "--limit" in arguments else None
    done = {os.path.basename(p)[:-3] for p in glob.glob("docs/tasks/done/*.md")}
    ready = [t for i, t in sorted(tasks.items())
             if i not in done and all(d in done for d in t["dependencies"])
             and (phase is None or int(t["Phase"]) <= int(phase))]
    ready.sort(key=lambda t: (int(t["Phase"]), t["Model"] == "owner", t["identifier"]))
    if limit is None:
        for task in ready:
            print("%s  phase %s  %-8s %s" % (task["identifier"], task["Phase"], task["Model"], task["title"]))
        print("%d ready, %d done, %d total" % (len(ready), len(done), len(tasks)))
        return
    batch, held_locks = [], set()
    for task in ready:
        if task["Model"] == "owner":
            continue
        if task["locks"] & held_locks or any(paths_collide(task["paths"], other["paths"]) for other in batch):
            continue
        batch.append(task)
        held_locks |= task["locks"]
        if len(batch) == limit:
            break
    for task in batch:
        print("%s  %-8s %s" % (task["identifier"], task["Model"], task["title"]))
    owner = [t["identifier"] for t in ready if t["Model"] == "owner"]
    if owner:
        print("Owner actions that are ready: " + ", ".join(owner))


def main():
    tasks, problems = load_tasks()
    command = sys.argv[1] if len(sys.argv) > 1 else "check"
    if command == "check":
        sys.exit(command_check(tasks, problems))
    if command == "index":
        command_index(tasks)
    elif command == "ready":
        command_ready(tasks, sys.argv[2:])
    else:
        print(__doc__)


if __name__ == "__main__":
    main()
