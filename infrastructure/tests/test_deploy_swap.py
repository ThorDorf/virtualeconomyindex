"""Tests of infrastructure/publish/deploy_swap.py. Run: python3 -m unittest infrastructure/tests/test_deploy_swap.py

The generated commands are run by a small interpreter of the four lftp commands they use, against a temporary folder.
"""

import contextlib
import importlib.util
import io
import shlex
import shutil
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "deploy_swap.py"
specification = importlib.util.spec_from_file_location("deploy_swap", SCRIPT)
deploy_swap = importlib.util.module_from_spec(specification)
specification.loader.exec_module(deploy_swap)

MANIFEST = deploy_swap.MANIFEST


def listing(folder):
    """The lines lftp "find -l ." prints for the folder."""
    lines = []
    for path in sorted(folder.rglob("*")):
        relative = path.relative_to(folder).as_posix()
        if path.is_dir():
            lines.append(f"drwxr-xr-x  user/group  0 2026-12-20 19:42:00 ./{relative}/")
        else:
            lines.append(f"-rw-r--r--  user/group  {path.stat().st_size} 2026-12-20 19:42:00 ./{relative}")
    return "\n".join(lines) + "\n"


def run_commands(site, command_file, stop_after=None):
    for line in command_file.read_text(encoding="utf-8").splitlines()[:stop_after]:
        name, *arguments = shlex.split(line)
        paths = [site / argument for argument in arguments if not argument.startswith("-")]
        if name == "mkdir":
            paths[0].mkdir(parents=True, exist_ok=True)
        elif name == "rm" and "-r" in arguments:
            shutil.rmtree(paths[0], ignore_errors=True)
        elif name == "rm":
            paths[0].unlink(missing_ok=True)
        elif name == "mv":
            # The FTP server of the suite refuses a rename onto an existing file.
            if paths[1].exists():
                raise AssertionError(f"{line}: the target exists")
            paths[0].rename(paths[1])
        else:
            raise AssertionError(f"Unknown command: {line}")


class DeploySwapTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.site = self.root / "site"
        self.commands = self.root / "commands"
        self.old_files = {
            "web.config": "old config",
            "Application.dll": "old binary",
            "da/Application.resources.dll": "old text",
            "Untouched.dll": "untouched",
            "App_Data/keys/key.xml": "key",
            MANIFEST: "old manifest",
        }
        self.new_files = {
            "web.config": "new config",
            "Application.dll": "new binary",
            "da/Application.resources.dll": "new text",
            "nl/With space & 'quote'.dll": "added",
            MANIFEST: "new manifest",
        }
        self.write(self.site, self.old_files)

    def write(self, folder, files):
        for relative, text in files.items():
            path = folder / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(text, encoding="utf-8")

    def site_files(self):
        return {
            path.relative_to(self.site).as_posix(): path.read_text(encoding="utf-8")
            for path in self.site.rglob("*")
            if path.is_file() and not path.relative_to(self.site).as_posix().startswith("App_Data/deploy-previous/")
        }

    def main(self, *arguments):
        output = io.StringIO()
        with contextlib.redirect_stdout(output), contextlib.redirect_stderr(output):
            return deploy_swap.main([str(argument) for argument in arguments]), output.getvalue()

    def prepare(self):
        changed = self.root / "changed.txt"
        changed.write_text("".join(f"{path}\n" for path in self.new_files if path != MANIFEST), encoding="utf-8")
        server = self.root / "server.txt"
        server.write_text(listing(self.site), encoding="utf-8")
        code, output = self.main("swap", changed, server, self.commands, "--sessions", 2)
        self.assertEqual(0, code, output)
        run_commands(self.site, self.commands / "prepare.lftp")
        self.write(self.site / deploy_swap.INCOMING_FOLDER, self.new_files)

    def restore(self):
        previous = self.root / "previous.txt"
        previous.write_text(listing(self.site / deploy_swap.PREVIOUS_FOLDER), encoding="utf-8")
        code, output = self.main("restore", previous, self.commands / "new-files.txt", self.commands, "--sessions", 2)
        self.assertEqual(0, code, output)
        for name in ("manifest-away", "restore-1", "restore-2", "manifest"):
            run_commands(self.site, self.commands / f"{name}.lftp")

    def assert_old_site(self):
        remaining = {path: text for path, text in self.site_files().items() if not path.startswith(deploy_swap.INCOMING_FOLDER)}
        self.assertEqual(self.old_files, remaining)

    def test_the_swap_puts_every_new_file_in_place(self):
        self.prepare()
        for name in ("manifest-away", "swap-1", "swap-2", "manifest"):
            run_commands(self.site, self.commands / f"{name}.lftp")
        self.assertEqual({**self.old_files, **self.new_files}, self.site_files())

    def test_the_restore_brings_back_exactly_the_old_files(self):
        self.prepare()
        for name in ("manifest-away", "swap-1", "swap-2", "manifest"):
            run_commands(self.site, self.commands / f"{name}.lftp")
        self.restore()
        self.assert_old_site()

    def test_the_restore_undoes_a_swap_that_stopped_at_any_command(self):
        self.prepare()
        first = len((self.commands / "swap-1.lftp").read_text(encoding="utf-8").splitlines())
        for stopped_after in range(first + 1):
            with self.subTest(stopped_after=stopped_after):
                shutil.rmtree(self.site)
                self.write(self.site, self.old_files)
                self.prepare()
                run_commands(self.site, self.commands / "manifest-away.lftp")
                run_commands(self.site, self.commands / "swap-1.lftp", stop_after=stopped_after)
                self.assertNotIn(MANIFEST, self.site_files())
                self.restore()
                self.assert_old_site()

    def test_a_name_that_differs_only_in_case_is_the_same_file(self):
        self.new_files = {"application.DLL": "new binary", MANIFEST: "new manifest"}
        self.prepare()
        commands = "".join((self.commands / f"swap-{index}.lftp").read_text(encoding="utf-8") for index in (1, 2))
        self.assertIn('mv "Application.dll" "App_Data/deploy-previous/Application.dll"', commands)
        self.assertEqual("", (self.commands / "new-files.txt").read_text(encoding="utf-8"))

    def test_without_a_listing_of_the_server_nothing_is_swapped(self):
        changed = self.root / "changed.txt"
        changed.write_text("web.config\n", encoding="utf-8")
        code, output = self.main("swap", changed, self.root / "absent.txt", self.commands)
        self.assertEqual(1, code)
        self.assertIn("Nothing was changed", output)
        self.assertFalse((self.commands / "swap-1.lftp").exists())


if __name__ == "__main__":
    unittest.main()
