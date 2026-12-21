"""Tests of infrastructure/publish/complete_web_config.py. Run: python3 -m unittest infrastructure/tests/test_complete_web_config.py"""

import json
import os
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ElementTree
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "complete_web_config.py"

# The web.config that `dotnet publish -r win-x86 --self-contained` writes for the Web project.
SAMPLE_WEB_CONFIG = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath=".\\VirtualEconomyIndex.Web.exe" stdoutLogEnabled="false" stdoutLogFile=".\\logs\\stdout" hostingModel="outofprocess" />
    </system.webServer>
  </location>
</configuration>
<!--ProjectGuid: 00000000-0000-0000-0000-000000000000-->
"""

DATABASE_USER = "test-database-user"
DATABASE_PASSWORD = "test-database-password-value"
OWNER_KEY = "test-owner-key-value"
EXAMPLE_API_KEY = "test-example-api-key-value"
FTP_PASSWORD = "test-ftp-password-value"
ARBITRAGE_VALUE = "test-arbitrage-value"
SECRET_VALUES = (DATABASE_PASSWORD, OWNER_KEY, EXAMPLE_API_KEY, FTP_PASSWORD, ARBITRAGE_VALUE)


class CompleteWebConfigTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.web_config = Path(self.directory.name) / "web.config"
        self.web_config.write_text(SAMPLE_WEB_CONFIG, encoding="utf-8")

    def tearDown(self):
        self.directory.cleanup()

    def environment(self, **overrides):
        environment = {
            key: value
            for key, value in os.environ.items()
            if key not in ("DATABASE_USER", "DATABASE_PASSWORD", "OWNER_KEY", "ALL_SECRETS")
        }
        environment.update(
            DATABASE_USER=DATABASE_USER,
            DATABASE_PASSWORD=DATABASE_PASSWORD,
            OWNER_KEY=OWNER_KEY,
            ALL_SECRETS=json.dumps(
                {
                    "FTP_HOST": "test-ftp-host",
                    "FTP_PASSWORD": FTP_PASSWORD,
                    "OWNER_KEY": OWNER_KEY,
                    "CONNECTORS__EXAMPLE__APIKEY": EXAMPLE_API_KEY,
                    "ARBITRAGE_EXAMPLE__KEY": ARBITRAGE_VALUE,
                    "github_token": "test-github-token",
                }
            ),
        )
        for key, value in overrides.items():
            if value is None:
                environment.pop(key, None)
            else:
                environment[key] = value
        return environment

    def run_script(self, environment):
        return subprocess.run(
            [sys.executable, "-I", str(SCRIPT), str(self.web_config)],
            env=environment,
            capture_output=True,
            text=True,
            check=False,
        )

    def environment_variables(self):
        root = ElementTree.parse(self.web_config).getroot()
        return {
            element.get("name"): element.get("value")
            for element in root.iter("environmentVariable")
        }

    def test_writes_variables_with_the_right_values(self):
        result = self.run_script(self.environment())
        self.assertEqual(result.returncode, 0, result.stderr)
        variables = self.environment_variables()
        self.assertEqual(variables["ASPNETCORE_ENVIRONMENT"], "Production")
        self.assertEqual(
            variables["ConnectionStrings__VirtualEconomyIndex"],
            "Server=mysql46.unoeuro.com;Database=virtualeconomyindex_com_db;"
            f"User ID={DATABASE_USER};Password={DATABASE_PASSWORD};SslMode=Preferred;CharSet=utf8mb4",
        )
        self.assertEqual(variables["Owner__Key"], OWNER_KEY)

    def test_sets_in_process_hosting(self):
        self.run_script(self.environment())
        root = ElementTree.parse(self.web_config).getroot()
        self.assertEqual(root.find(".//aspNetCore").get("hostingModel"), "inprocess")

    def test_stdout_log_is_off_unless_asked_for(self):
        self.assertEqual(self.run_script(self.environment()).returncode, 0)
        asp_net_core = ElementTree.parse(self.web_config).getroot().find(".//aspNetCore")
        self.assertEqual(asp_net_core.get("stdoutLogEnabled"), "false")

    def test_stdout_log_goes_to_app_data_when_asked_for(self):
        self.assertEqual(self.run_script(self.environment(STDOUT_LOG="true")).returncode, 0)
        asp_net_core = ElementTree.parse(self.web_config).getroot().find(".//aspNetCore")
        self.assertEqual(asp_net_core.get("stdoutLogEnabled"), "true")
        self.assertEqual(asp_net_core.get("stdoutLogFile"), r".\App_Data\logs\stdout")

    def test_redirect_rule_exists_once_after_running_twice(self):
        self.assertEqual(self.run_script(self.environment()).returncode, 0)
        self.assertEqual(self.run_script(self.environment()).returncode, 0)
        root = ElementTree.parse(self.web_config).getroot()
        rules = root.findall(".//system.webServer/rewrite/rules/rule")
        self.assertEqual(len(rules), 1)
        rule = rules[0]
        self.assertEqual(rule.find("conditions/add").get("input"), "{HTTP_HOST}")
        self.assertEqual(rule.find("conditions/add").get("pattern"), r"^www\.virtualeconomyindex\.com$")
        action = rule.find("action")
        self.assertEqual(action.get("type"), "Redirect")
        self.assertEqual(action.get("redirectType"), "Permanent")
        self.assertEqual(action.get("url"), "https://virtualeconomyindex.com/{R:1}")

    def test_running_twice_keeps_one_of_each_variable(self):
        self.run_script(self.environment())
        self.run_script(self.environment())
        root = ElementTree.parse(self.web_config).getroot()
        names = [element.get("name") for element in root.iter("environmentVariable")]
        self.assertEqual(len(names), len(set(names)))

    def test_double_underscore_secret_becomes_variable_and_others_do_not(self):
        self.run_script(self.environment())
        variables = self.environment_variables()
        self.assertEqual(variables["CONNECTORS__EXAMPLE__APIKEY"], EXAMPLE_API_KEY)
        self.assertNotIn("FTP_PASSWORD", variables)
        self.assertNotIn("FTP_HOST", variables)
        self.assertNotIn("ARBITRAGE_EXAMPLE__KEY", variables)
        self.assertNotIn(FTP_PASSWORD, self.web_config.read_text(encoding="utf-8"))

    def test_missing_owner_key_exits_1_and_names_it(self):
        result = self.run_script(self.environment(OWNER_KEY=None))
        self.assertEqual(result.returncode, 1)
        self.assertIn("OWNER_KEY", result.stderr)
        self.assertEqual(self.web_config.read_text(encoding="utf-8"), SAMPLE_WEB_CONFIG)

    def test_invalid_all_secrets_exits_1_without_echoing_it(self):
        result = self.run_script(self.environment(ALL_SECRETS="not json " + FTP_PASSWORD))
        self.assertEqual(result.returncode, 1)
        self.assertIn("ALL_SECRETS", result.stderr)
        self.assertNotIn(FTP_PASSWORD, result.stderr + result.stdout)

    def test_no_secret_value_in_output(self):
        result = self.run_script(self.environment())
        self.assertEqual(result.returncode, 0, result.stderr)
        output = result.stdout + result.stderr
        for value in SECRET_VALUES:
            self.assertNotIn(value, output)
        self.assertIn("Owner__Key", result.stdout)
        self.assertIn("CONNECTORS__EXAMPLE__APIKEY", result.stdout)


if __name__ == "__main__":
    unittest.main()
