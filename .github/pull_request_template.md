Task: <TASK-ID> <title> (`docs/tasks/<CODE>-<workstream>.md`)

## What changed

-

## Checklist

- [ ] One task only; the branch is `task/<TASK-ID>-<short-name>` and the title is `<TASK-ID> <title>`.
- [ ] Only the task's owned paths changed, plus `docs/tasks/done/<TASK-ID>.md` and `packages.lock.json` files; the locks the task needs are held.
- [ ] The completion note `docs/tasks/done/<TASK-ID>.md` is written (format in `docs/tasks/README.md`), including any "Verify" results.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` passes.
- [ ] `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` passes, and tests for the new code are in this pull request.
- [ ] No secret, password, key or connection string with a real password is committed.
