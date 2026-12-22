"""Tests of infrastructure/publish/health_check.py. Run: python3 -m unittest infrastructure/tests/test_health_check.py"""

import contextlib
import importlib.util
import io
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "health_check.py"
specification = importlib.util.spec_from_file_location("health_check", SCRIPT)
health_check = importlib.util.module_from_spec(specification)
specification.loader.exec_module(health_check)


class HealthCheckTests(unittest.TestCase):
    def check(self, answers, seconds=5):
        """Serves the answers in order (the last one repeats); returns the exit code, the output and the request count."""
        requests = []

        class Handler(BaseHTTPRequestHandler):
            def do_GET(self):  # noqa: N802 (name required by BaseHTTPRequestHandler)
                requests.append(self.path)
                self.send_response(answers[min(len(requests), len(answers)) - 1])
                self.end_headers()

            def log_message(self, *arguments):
                pass

        server = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        threading.Thread(target=server.serve_forever, daemon=True).start()
        self.addCleanup(server.server_close)
        self.addCleanup(server.shutdown)
        output = io.StringIO()
        with contextlib.redirect_stdout(output), contextlib.redirect_stderr(io.StringIO()):
            code = health_check.main([f"http://127.0.0.1:{server.server_port}/health", "--seconds", str(seconds), "--interval", "0.01"])
        return code, output.getvalue(), len(requests)

    def test_it_waits_through_the_restart(self):
        self.assertEqual((0, "result=200\n", 4), self.check([503, 500, 503, 200]))

    def test_it_gives_up_early_when_the_application_does_not_start(self):
        self.assertEqual((1, "result=500\n", 4), self.check([500]))

    def test_it_gives_up_after_the_deadline(self):
        code, output, _ = self.check([503], seconds=0.1)
        self.assertEqual((1, "result=503\n"), (code, output))


if __name__ == "__main__":
    unittest.main()
