"""Tests of infrastructure/publish/deploy_plan.py. Run: python3 -m unittest infrastructure/tests/test_deploy_plan.py"""

import contextlib
import importlib.util
import io
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "deploy_plan.py"
specification = importlib.util.spec_from_file_location("deploy_plan", SCRIPT)
deploy_plan = importlib.util.module_from_spec(specification)
specification.loader.exec_module(deploy_plan)


class DeployPlanTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.root = Path(self.directory.name)
        self.publish = self.root / "publish"
        self.write("VirtualEconomyIndex.Web.dll", "binary one")
        self.write("content/guides/a.md", "guide a")
        self.write("wwwroot/site.css", "body {}")
        self.write("App_Data/runtime.txt", "never uploaded")

    def tearDown(self):
        self.directory.cleanup()

    def write(self, relative, text):
        path = self.publish / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def plan(self, previous_manifest=None, server_differences=None):
        arguments = [str(self.publish), str(self.root / "new-manifest.txt"), str(self.root / "changed.txt")]
        if previous_manifest is not None:
            arguments += ["--previous-manifest", str(previous_manifest)]
        if server_differences is not None:
            arguments += ["--server-differences", str(server_differences)]
        output = io.StringIO()
        with contextlib.redirect_stdout(output), contextlib.redirect_stderr(io.StringIO()):
            self.assertEqual(0, deploy_plan.main(arguments))
        outputs = dict(line.split("=", 1) for line in output.getvalue().splitlines())
        changed = (self.root / "changed.txt").read_text(encoding="utf-8").splitlines()
        return outputs, changed

    def test_without_a_previous_manifest_every_file_but_app_data_is_uploaded_and_the_site_goes_offline(self):
        outputs, changed = self.plan(previous_manifest=self.root / "missing.txt")

        self.assertEqual(["VirtualEconomyIndex.Web.dll", "content/guides/a.md", "wwwroot/site.css"], changed)
        self.assertEqual({"changed-count": "3", "offline-needed": "true"}, outputs)

    def test_an_unchanged_build_uploads_nothing(self):
        self.plan()
        previous = self.root / "previous.txt"
        (self.root / "new-manifest.txt").rename(previous)

        outputs, changed = self.plan(previous_manifest=previous)

        self.assertEqual([], changed)
        self.assertEqual({"changed-count": "0", "offline-needed": "false"}, outputs)

    def test_a_content_edit_uploads_one_file_and_keeps_the_site_online(self):
        self.plan()
        previous = self.root / "previous.txt"
        (self.root / "new-manifest.txt").rename(previous)
        self.write("content/guides/a.md", "guide a, edited")
        self.write("content/guides/b.md", "new guide")

        outputs, changed = self.plan(previous_manifest=previous)

        self.assertEqual(["content/guides/a.md", "content/guides/b.md"], changed)
        self.assertEqual("false", outputs["offline-needed"])

    def test_a_changed_binary_takes_the_site_offline(self):
        self.plan()
        previous = self.root / "previous.txt"
        (self.root / "new-manifest.txt").rename(previous)
        self.write("VirtualEconomyIndex.Web.dll", "binary two")

        outputs, changed = self.plan(previous_manifest=previous)

        self.assertEqual(["VirtualEconomyIndex.Web.dll"], changed)
        self.assertEqual("true", outputs["offline-needed"])

    def test_a_file_missing_on_the_server_is_uploaded_though_the_manifest_lists_it(self):
        self.plan()
        previous = self.root / "previous.txt"
        (self.root / "new-manifest.txt").rename(previous)
        self.write("content/guides/with space.md", "new")
        self.plan()
        (self.root / "new-manifest.txt").rename(previous)
        publish = self.publish.resolve().as_posix()
        differences = self.root / "differences.txt"
        differences.write_text(
            "mkdir -p ftp://user@host/public_html\n"
            f"get -O ftp://user@host/public_html file:{publish}/VirtualEconomyIndex.Web.dll\n"
            f"get -e -O ftp://user@host/public_html/content/guides file:{publish}/content/guides/with%20space.md\n",
            encoding="utf-8",
        )

        outputs, changed = self.plan(previous_manifest=previous, server_differences=differences)

        self.assertEqual(["VirtualEconomyIndex.Web.dll", "content/guides/with space.md"], changed)
        self.assertEqual("true", outputs["offline-needed"])

    def test_the_manifest_lists_hash_and_path_per_line(self):
        self.plan()

        lines = (self.root / "new-manifest.txt").read_text(encoding="utf-8").splitlines()

        self.assertEqual(3, len(lines))
        digest, relative = lines[0].split(" ", 1)
        self.assertEqual(64, len(digest))
        self.assertEqual("VirtualEconomyIndex.Web.dll", relative)


if __name__ == "__main__":
    unittest.main()
