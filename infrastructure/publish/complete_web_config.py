#!/usr/bin/env python3
"""Complete the web.config that `dotnet publish` writes into the one the simply.com suite needs.

Usage: complete_web_config.py <path to web.config>

Reads the environment variables DATABASE_USER, DATABASE_PASSWORD, OWNER_KEY and ALL_SECRETS
(a JSON object, the workflow passes toJSON(secrets)), and the lines of production.environment
next to this script. Then, inside <aspNetCore>, it sets hostingModel="inprocess" and writes one
<environmentVariable> per variable, and under <system.webServer> it adds the rewrite rule that
redirects www to the apex domain with status 301 (decision HOST-4).

It prints the names it sets and never a value. It exits 1 naming any missing variable.
"""

import json
import os
import sys
import tempfile
import xml.etree.ElementTree as ElementTree
from pathlib import Path

ENVIRONMENT_FILE = Path(__file__).resolve().parent / "production.environment"
REQUIRED_ENVIRONMENT_VARIABLES = ("DATABASE_USER", "DATABASE_PASSWORD", "OWNER_KEY", "ALL_SECRETS")
REQUIRED_ENVIRONMENT_FILE_NAMES = ("DATABASE_HOST", "DATABASE_NAME")
CONNECTION_STRING_NAME = "ConnectionStrings__VirtualEconomyIndex"
OWNER_KEY_NAME = "Owner__Key"
# Secrets whose names start with this prefix belong to the CS Arbitrage plan (decision REPO-1).
RESERVED_SECRET_PREFIX = "ARBITRAGE_"
# When the environment variable STDOUT_LOG is "true", the application's console output (including a startup exception)
# is written to this folder; App_Data is the folder the suite lets the application write to.
STDOUT_LOG_FILE = r".\App_Data\logs\stdout"

REDIRECT_RULE_NAME = "Redirect www to apex domain"
REDIRECT_HOST_PATTERN = r"^www\.virtualeconomyindex\.com$"
# The URL a site-level rule matches has no leading slash, so the slash is written here.
REDIRECT_TARGET = "https://virtualeconomyindex.com/{R:1}"


class CompletionError(Exception):
    """A problem that stops the script with exit code 1 and a message without secret values."""


def read_environment_file(path):
    values = {}
    for line_number, raw_line in enumerate(path.read_text(encoding="utf-8").splitlines(), start=1):
        line = raw_line.strip()
        if not line or line.startswith("#"):
            continue
        name, separator, value = line.partition("=")
        name = name.strip()
        if not separator or not name:
            raise CompletionError(f"{path.name} line {line_number} is not NAME=value.")
        values[name] = value.strip()
    return values


def read_secret_variables(all_secrets_json):
    try:
        all_secrets = json.loads(all_secrets_json)
    except json.JSONDecodeError:
        raise CompletionError("ALL_SECRETS is not valid JSON.") from None
    if not isinstance(all_secrets, dict):
        raise CompletionError("ALL_SECRETS is not a JSON object.")
    return {
        name: str(value)
        for name, value in all_secrets.items()
        if "__" in name and not name.upper().startswith(RESERVED_SECRET_PREFIX)
    }


def collect_variables(environment):
    missing = [name for name in REQUIRED_ENVIRONMENT_VARIABLES if not environment.get(name)]
    if missing:
        raise CompletionError("Missing environment variable(s): " + ", ".join(missing))
    file_values = read_environment_file(ENVIRONMENT_FILE)
    missing = [name for name in REQUIRED_ENVIRONMENT_FILE_NAMES if not file_values.get(name)]
    if missing:
        raise CompletionError(f"Missing in {ENVIRONMENT_FILE.name}: " + ", ".join(missing))

    variables = dict(file_values)
    variables.update(read_secret_variables(environment["ALL_SECRETS"]))
    variables[CONNECTION_STRING_NAME] = (
        f"Server={file_values['DATABASE_HOST']};"
        f"Database={file_values['DATABASE_NAME']};"
        f"User ID={environment['DATABASE_USER']};"
        f"Password={environment['DATABASE_PASSWORD']};"
        "SslMode=Preferred;CharSet=utf8mb4"
    )
    variables[OWNER_KEY_NAME] = environment["OWNER_KEY"]
    return variables


def find_single(root, tag):
    elements = list(root.iter(tag))
    if len(elements) != 1:
        raise CompletionError(f"web.config must contain exactly one <{tag}>; found {len(elements)}.")
    return elements[0]


def set_environment_variables(asp_net_core, variables):
    asp_net_core.set("hostingModel", "inprocess")
    container = asp_net_core.find("environmentVariables")
    if container is None:
        container = ElementTree.SubElement(asp_net_core, "environmentVariables")
    for existing in list(container.findall("environmentVariable")):
        if existing.get("name") in variables:
            container.remove(existing)
    for name, value in variables.items():
        ElementTree.SubElement(container, "environmentVariable", {"name": name, "value": value})


def set_redirect_rule(web_server):
    rewrite = web_server.find("rewrite")
    if rewrite is None:
        rewrite = ElementTree.SubElement(web_server, "rewrite")
    rules = rewrite.find("rules")
    if rules is None:
        rules = ElementTree.SubElement(rewrite, "rules")
    for existing in list(rules.findall("rule")):
        if existing.get("name") == REDIRECT_RULE_NAME:
            rules.remove(existing)
    rule = ElementTree.Element("rule", {"name": REDIRECT_RULE_NAME, "stopProcessing": "true"})
    ElementTree.SubElement(rule, "match", {"url": "(.*)"})
    conditions = ElementTree.SubElement(rule, "conditions")
    ElementTree.SubElement(conditions, "add", {"input": "{HTTP_HOST}", "pattern": REDIRECT_HOST_PATTERN})
    ElementTree.SubElement(
        rule, "action", {"type": "Redirect", "url": REDIRECT_TARGET, "redirectType": "Permanent"}
    )
    rules.insert(0, rule)


def write_atomically(tree, path):
    ElementTree.indent(tree, space="  ")
    file_descriptor, temporary_path = tempfile.mkstemp(dir=path.parent, prefix=".web.config.", suffix=".tmp")
    try:
        with os.fdopen(file_descriptor, "wb") as temporary_file:
            tree.write(temporary_file, encoding="utf-8", xml_declaration=True)
        os.replace(temporary_path, path)
    except BaseException:
        if os.path.exists(temporary_path):
            os.remove(temporary_path)
        raise


def complete(web_config_path, environment):
    if not web_config_path.is_file():
        raise CompletionError(f"File not found: {web_config_path}")
    variables = collect_variables(environment)
    try:
        tree = ElementTree.parse(web_config_path)
    except ElementTree.ParseError as error:
        raise CompletionError(f"{web_config_path} is not valid XML: {error}") from None
    root = tree.getroot()
    asp_net_core = find_single(root, "aspNetCore")
    set_environment_variables(asp_net_core, variables)
    stdout_log = environment.get("STDOUT_LOG", "false") == "true"
    asp_net_core.set("stdoutLogEnabled", "true" if stdout_log else "false")
    if stdout_log:
        asp_net_core.set("stdoutLogFile", STDOUT_LOG_FILE)
    set_redirect_rule(find_single(root, "system.webServer"))
    write_atomically(tree, web_config_path)
    print(f"Completed {web_config_path}")
    print('Set hostingModel="inprocess"')
    print(f"Set rewrite rule: {REDIRECT_RULE_NAME}")
    print(f"Set stdoutLogEnabled=\"{'true' if stdout_log else 'false'}\"")
    for name in sorted(variables):
        print(f"Set environment variable: {name}")


def main(arguments):
    if len(arguments) != 1:
        print("Usage: complete_web_config.py <path to web.config>", file=sys.stderr)
        return 1
    try:
        complete(Path(arguments[0]), os.environ)
    except CompletionError as error:
        print(f"Error: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
