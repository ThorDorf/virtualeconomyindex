#!/usr/bin/env python3
"""Prints the end of a log with secrets removed, for a public workflow log (deploy.yml).

Removes every value of the environment variables named in REDACT_VARIABLES (comma-separated), and any text that looks
like a connection-string or key-value secret (Password=, Pwd=, User ID=, Uid=, Server=, key=, token=, secret=).

Usage: redact_log.py LOG_FILE [--lines N]
"""

import argparse
import os
import re
import sys

SECRET_PATTERN = re.compile(
    r"(?i)\b(password|pwd|user id|userid|uid|user|server|host|database|key|token|secret)(\s*[=:]\s*)([^;\s\"',]+)"
)


def redact(text, secret_values):
    for value in sorted((value for value in secret_values if len(value) >= 4), key=len, reverse=True):
        text = text.replace(value, "[redacted]")
    return SECRET_PATTERN.sub(lambda match: match.group(1) + match.group(2) + "[redacted]", text)


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("log_file")
    parser.add_argument("--lines", type=int, default=200)
    options = parser.parse_args(arguments)

    names = [name.strip() for name in os.environ.get("REDACT_VARIABLES", "").split(",") if name.strip()]
    secret_values = [os.environ[name] for name in names if os.environ.get(name)]
    with open(options.log_file, encoding="utf-8", errors="replace") as log:
        lines = log.read().splitlines()[-options.lines:]
    for line in lines:
        print(redact(line, secret_values))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
