"""Tests of infrastructure/publish/smoke_test.py. Run: python3 -m unittest infrastructure/tests/test_smoke_test.py"""

import contextlib
import importlib.util
import io
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "smoke_test.py"
specification = importlib.util.spec_from_file_location("smoke_test", SCRIPT)
smoke_test = importlib.util.module_from_spec(specification)
specification.loader.exec_module(smoke_test)

HOME_PAGE = """<!DOCTYPE html>
<html><body>
<header><a href="/">Home</a><nav><a href="/games/">Games</a><a href="/missing/">Missing</a></nav></header>
<main><a href="/not-in-header-or-footer/">Body link</a></main>
<footer>
  <a href="/legal/privacy/#top">Privacy</a>
  <a href="https://elsewhere.example/">Elsewhere</a>
  <a href="mailto:contact@example.com">Mail</a>
  <a href="/games/">Games again</a>
</footer>
</body></html>"""


class SiteHandler(BaseHTTPRequestHandler):
    def do_GET(self):  # noqa: N802 (name required by BaseHTTPRequestHandler)
        if self.path == "/":
            self.answer(200, HOME_PAGE)
        elif self.path in ("/health", "/games/", "/legal/privacy/"):
            self.answer(200, "ok")
        else:
            self.answer(404, "not found")

    def answer(self, status, body):
        encoded = body.encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(encoded)))
        self.end_headers()
        self.wfile.write(encoded)

    def log_message(self, format, *arguments):  # noqa: A002 (signature of the base class)
        pass


class AddressesToCheckTests(unittest.TestCase):
    def test_only_on_site_header_and_footer_links_once_each_without_fragments(self):
        addresses = smoke_test.addresses_to_check("https://site.example", HOME_PAGE)

        self.assertEqual(
            [
                "https://site.example/health",
                "https://site.example/",
                "https://site.example/games/",
                "https://site.example/missing/",
                "https://site.example/legal/privacy/",
            ],
            addresses,
        )


class MainTests(unittest.TestCase):
    def setUp(self):
        self.server = ThreadingHTTPServer(("127.0.0.1", 0), SiteHandler)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        self.site_url = f"http://127.0.0.1:{self.server.server_address[1]}"

    def tearDown(self):
        self.server.shutdown()
        self.server.server_close()

    def test_a_broken_header_link_fails_and_is_named(self):
        standard_error = io.StringIO()
        with contextlib.redirect_stderr(standard_error), contextlib.redirect_stdout(io.StringIO()):
            exit_code = smoke_test.main([self.site_url, "--attempts", "1", "--pause-seconds", "0"])

        self.assertEqual(1, exit_code)
        self.assertIn(f"{self.site_url}/missing/ answered 404", standard_error.getvalue())

    def test_all_links_answering_200_passes(self):
        global HOME_PAGE
        original = HOME_PAGE
        HOME_PAGE = original.replace('<a href="/missing/">Missing</a>', "")
        try:
            with contextlib.redirect_stdout(io.StringIO()):
                exit_code = smoke_test.main([self.site_url, "--attempts", "1", "--pause-seconds", "0"])
        finally:
            HOME_PAGE = original

        self.assertEqual(0, exit_code)


if __name__ == "__main__":
    unittest.main()
