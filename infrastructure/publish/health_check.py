#!/usr/bin/env python3
"""Waits until the site's /health answers 200 (deploy.yml).

/health itself answers only 200 or 503, so a 500 comes from IIS: the application failed to start (500.30). After
--failed-start-answers of them in a row the check gives up early, so the previous files go back sooner.

Usage: health_check.py HEALTH_URL [--seconds 120] [--interval 10] [--failed-start-answers 4]
Prints "result=<last status>" for $GITHUB_OUTPUT on standard output and every answer on standard error.
Exits 1 when /health did not answer 200.
"""

import argparse
import sys
import time
import urllib.error
import urllib.request


def request_status(url, timeout):
    """The status code and the start of the body; status 0 when nothing answered."""
    request = urllib.request.Request(url, headers={"User-Agent": "deploy-health-check"})
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            return response.status, response.read(2000).decode("utf-8", errors="replace")
    except urllib.error.HTTPError as error:
        with error:
            return error.code, error.read(2000).decode("utf-8", errors="replace")
    except OSError as error:
        return 0, str(error)


def wait_until_healthy(url, seconds, interval, failed_start_answers):
    deadline = time.monotonic() + seconds
    failed_starts = 0
    while True:
        status, body = request_status(url, max(interval, 1))
        print(f"{time.strftime('%H:%M:%S', time.gmtime())} {url} answered {status}", file=sys.stderr)
        if status == 200:
            return status
        failed_starts = failed_starts + 1 if status == 500 else 0
        if failed_starts >= failed_start_answers:
            print(f"The application failed to start: {failed_starts} answers of 500 in a row.", file=sys.stderr)
            break
        if time.monotonic() >= deadline:
            print(f"No 200 within {seconds} seconds.", file=sys.stderr)
            break
        time.sleep(interval)
    print(f"Last answer:\n{body}", file=sys.stderr)
    return status


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("url")
    parser.add_argument("--seconds", type=float, default=120)
    parser.add_argument("--interval", type=float, default=10)
    parser.add_argument("--failed-start-answers", type=int, default=4)
    options = parser.parse_args(arguments)
    status = wait_until_healthy(options.url, options.seconds, options.interval, options.failed_start_answers)
    print(f"result={status}")
    return 0 if status == 200 else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
