"""Tests of infrastructure/publish/redact_log.py. Run: python3 -m unittest infrastructure/tests/test_redact_log.py"""

import importlib.util
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "redact_log.py"
specification = importlib.util.spec_from_file_location("redact_log", SCRIPT)
redact_log = importlib.util.module_from_spec(specification)
specification.loader.exec_module(redact_log)


class RedactTests(unittest.TestCase):
    def test_connection_string_parts_are_removed(self):
        line = "Server=mysql46.example.com;Database=site_db;User ID=site_user;Password=Very$ecret1;SslMode=Preferred"

        redacted = redact_log.redact(line, [])

        for secret in ("mysql46.example.com", "site_db", "site_user", "Very$ecret1"):
            self.assertNotIn(secret, redacted)
        self.assertIn("SslMode=Preferred", redacted)

    def test_known_secret_values_are_removed_anywhere(self):
        redacted = redact_log.redact("Access denied for 'owner-key-value' at stage 3", ["owner-key-value"])

        self.assertEqual("Access denied for '[redacted]' at stage 3", redacted)

    def test_an_exception_line_is_kept(self):
        line = "Unhandled exception. System.IO.FileNotFoundException: Could not load file or assembly 'Example, Version=1.0.0.0'"

        self.assertEqual(line, redact_log.redact(line, []))


if __name__ == "__main__":
    unittest.main()
