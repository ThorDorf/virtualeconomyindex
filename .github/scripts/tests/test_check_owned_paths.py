"""Tests for check_owned_paths.py. Run: python3 -m unittest discover -s .github/scripts/tests

Each test builds a throwaway git repository with one workstream file, so the script reads
the task fields from a real base ref exactly as it does in continuous integration.
"""
import os
import subprocess
import sys
import tempfile
import textwrap
import unittest

SCRIPT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "check_owned_paths.py")

WORKSTREAM_FILE = textwrap.dedent(
    """\
    # Probe workstream

    ## Tasks

    ### PRB-001 Folder and file

    - Phase: 0
    - Size: S
    - Model: fast
    - Provides: none
    - Depends on: none
    - Locks: none
    - Owned paths: `site/src/Probe/Feature/`, `site/src/Probe/Single.cs`
    - Read first: none

    **Goal.** Probe.

    ### PRB-002 Pattern

    - Phase: 0
    - Size: S
    - Model: fast
    - Provides: none
    - Depends on: none
    - Locks: schema
    - Owned paths: `site/src/*/AssemblyMarker.cs`, `site/src/VirtualEconomyIndex.Data/Migrations/*Probe002*`
    - Read first: none

    ### PRB-003 Owner action

    - Phase: 0
    - Size: S
    - Model: owner
    - Provides: none
    - Depends on: none
    - Locks: none
    - Owned paths: none
    - Read first: none

    ### PRB-004 Packages, schema and infrastructure

    - Phase: 0
    - Size: S
    - Model: fast
    - Provides: none
    - Depends on: none
    - Locks: packages, schema, infrastructure
    - Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `.github/workflows/build-and-test.yml`
    - Read first: none

    ### PRB-005 Same paths without locks

    - Phase: 0
    - Size: S
    - Model: fast
    - Provides: none
    - Depends on: none
    - Locks: none
    - Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Data/Migrations/`, `.github/workflows/build-and-test.yml`
    - Read first: none
    """
)

EXISTING_MIGRATION = "site/src/VirtualEconomyIndex.Data/Migrations/20260101000000_Existing.cs"


class CheckOwnedPathsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temporary_directory = tempfile.TemporaryDirectory()
        cls.repository = cls.temporary_directory.name
        cls.git("init", "--quiet", "--initial-branch=main")
        cls.write("docs/tasks/PRB-probe.md", WORKSTREAM_FILE)
        cls.write("docs/tasks/README.md", "# Not a workstream file\n")
        cls.write(EXISTING_MIGRATION, "// existing\n")
        cls.git("add", "--all")
        cls.git("commit", "--quiet", "--message", "Base")
        cls.write("docs/tasks/done/PRB-001.md", "# PRB-001\n")
        cls.write("site/src/Probe/Feature/Thing.cs", "// thing\n")
        cls.write("README.md", "changed\n")
        cls.git("checkout", "--quiet", "-b", "task/PRB-001-folder-and-file")
        cls.git("add", "--all")
        cls.git("commit", "--quiet", "--message", "Task")

    @classmethod
    def tearDownClass(cls):
        cls.temporary_directory.cleanup()

    @classmethod
    def git(cls, *arguments):
        environment = dict(
            os.environ,
            GIT_AUTHOR_NAME="Test",
            GIT_AUTHOR_EMAIL="test@example.invalid",
            GIT_COMMITTER_NAME="Test",
            GIT_COMMITTER_EMAIL="test@example.invalid",
            GIT_CONFIG_GLOBAL=os.devnull,
            GIT_CONFIG_NOSYSTEM="1",
        )
        subprocess.run(["git", *arguments], cwd=cls.repository, env=environment, check=True, capture_output=True)

    @classmethod
    def write(cls, relative_path, content):
        full_path = os.path.join(cls.repository, relative_path)
        os.makedirs(os.path.dirname(full_path), exist_ok=True)
        with open(full_path, "w", encoding="utf-8") as file:
            file.write(content)

    def run_check(self, branch, *changed_files, base="main"):
        arguments = [sys.executable, SCRIPT, "--branch", branch, "--base", base]
        for path in changed_files:
            arguments += ["--changed-file", path]
        result = subprocess.run(arguments, cwd=self.repository, capture_output=True, text=True)
        return result.returncode, result.stdout + result.stderr

    def assert_passes(self, branch, *changed_files):
        code, output = self.run_check(branch, *changed_files)
        self.assertEqual(code, 0, output)
        return output

    def assert_fails(self, branch, *changed_files, offending=None):
        code, output = self.run_check(branch, *changed_files)
        self.assertEqual(code, 1, output)
        if offending is not None:
            self.assertIn("OFFENDING " + offending, output)
        return output

    def test_file_inside_owned_folder_passes(self):
        self.assert_passes(
            "task/PRB-001-folder", "site/src/Probe/Feature/Deep/Thing.cs", "docs/tasks/done/PRB-001.md"
        )

    def test_owned_single_file_passes(self):
        self.assert_passes("task/PRB-001-folder", "site/src/Probe/Single.cs", "docs/tasks/done/PRB-001.md")

    def test_pattern_matches_with_fnmatch(self):
        self.assert_passes(
            "task/PRB-002-pattern",
            "site/src/VirtualEconomyIndex.Web/AssemblyMarker.cs",
            "site/src/VirtualEconomyIndex.Data/Migrations/20260102000000_Probe002Add.cs",
            "docs/tasks/done/PRB-002.md",
        )

    def test_pattern_rejects_other_file_name(self):
        self.assert_fails(
            "task/PRB-002-pattern",
            "site/src/VirtualEconomyIndex.Web/Program.cs",
            "docs/tasks/done/PRB-002.md",
            offending="site/src/VirtualEconomyIndex.Web/Program.cs",
        )

    def test_file_outside_owned_paths_fails(self):
        self.assert_fails(
            "task/PRB-001-folder", "README.md", "docs/tasks/done/PRB-001.md", offending="README.md"
        )

    def test_owned_paths_none_allows_only_completion_note(self):
        self.assert_passes("task/PRB-003-owner", "docs/tasks/done/PRB-003.md")
        self.assert_fails(
            "task/PRB-003-owner", "docs/tasks/done/PRB-003.md", "site/x.cs", offending="site/x.cs"
        )

    def test_missing_completion_note_fails(self):
        self.assert_fails("task/PRB-001-folder", "site/src/Probe/Single.cs", offending="docs/tasks/done/PRB-001.md")

    def test_other_task_completion_note_is_not_allowed(self):
        self.assert_fails(
            "task/PRB-001-folder",
            "docs/tasks/done/PRB-001.md",
            "docs/tasks/done/PRB-002.md",
            offending="docs/tasks/done/PRB-002.md",
        )

    def test_any_packages_lock_file_is_allowed(self):
        self.assert_passes(
            "task/PRB-001-folder",
            "site/tests/VirtualEconomyIndex.Web.Tests/packages.lock.json",
            "docs/tasks/done/PRB-001.md",
        )

    def test_package_versions_file_needs_packages_lock(self):
        self.assert_passes("task/PRB-004-locks", "site/Directory.Packages.props", "docs/tasks/done/PRB-004.md")
        output = self.assert_fails(
            "task/PRB-005-no-locks", "site/Directory.Packages.props", "docs/tasks/done/PRB-005.md"
        )
        self.assertIn("needs the lock 'packages'", output)

    def test_new_migration_needs_schema_lock(self):
        new_migration = "site/src/VirtualEconomyIndex.Data/Migrations/20260103000000_New.cs"
        self.assert_passes("task/PRB-004-locks", new_migration, "docs/tasks/done/PRB-004.md")
        output = self.assert_fails("task/PRB-005-no-locks", new_migration, "docs/tasks/done/PRB-005.md")
        self.assertIn("needs the lock 'schema'", output)

    def test_changed_existing_migration_does_not_need_schema_lock(self):
        self.assert_passes("task/PRB-005-no-locks", EXISTING_MIGRATION, "docs/tasks/done/PRB-005.md")

    def test_workflow_needs_infrastructure_lock(self):
        workflow = ".github/workflows/build-and-test.yml"
        self.assert_passes("task/PRB-004-locks", workflow, "docs/tasks/done/PRB-004.md")
        output = self.assert_fails("task/PRB-005-no-locks", workflow, "docs/tasks/done/PRB-005.md")
        self.assertIn("needs the lock 'infrastructure'", output)

    def test_bad_branch_name_fails(self):
        for branch in ("feature/something", "task/PRB-1-short-number", "task/PRB-001", "main"):
            with self.subTest(branch=branch):
                output = self.assert_fails(branch, "README.md")
                self.assertIn("does not match", output)

    def test_unknown_task_fails(self):
        output = self.assert_fails("task/PRB-099-missing", "docs/tasks/done/PRB-099.md")
        self.assertIn("was not found", output)

    def test_skipped_branches_pass_whatever_they_change(self):
        for branch in ("dependabot/nuget/xunit-3.0.0", "planning/new-backlog"):
            with self.subTest(branch=branch):
                output = self.assert_passes(branch, "README.md", "site/Directory.Packages.props")
                self.assertIn("skipped", output)

    def test_shared_prefix_is_rejected(self):
        self.assert_fails(
            "task/PRB-001-folder",
            "site/src/Probe/FeatureExtra/Thing.cs",
            "site/src/Probe/Single.cs.bak",
            "docs/tasks/done/PRB-001.md",
            offending="site/src/Probe/FeatureExtra/Thing.cs",
        )
        code, output = self.run_check("task/PRB-001-folder", "site/src/Probe/Single.cs.bak", "docs/tasks/done/PRB-001.md")
        self.assertEqual(code, 1, output)

    def test_lower_case_code_in_branch_finds_task(self):
        self.assert_passes("task/prb-001-folder", "site/src/Probe/Single.cs", "docs/tasks/done/PRB-001.md")

    def test_git_diff_mode_reads_changes_and_completion_note_from_head(self):
        output = self.assert_fails("task/PRB-001-folder-and-file", offending="README.md")
        self.assertIn("3 changed files", output)
        self.assertNotIn("completion note is missing", output)


if __name__ == "__main__":
    unittest.main()
