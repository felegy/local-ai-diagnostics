"""Compares this program with independent tools (ADR-0037). CI runs it, the program never does.

    python3 -I tests/oracles.py TREES

TREES is the directory that the test OracleTreeTests writes: tests/LocalAgent.Tests/bin/Release/net10.0/oracle-trees.
It needs PyYAML and jsonschema, for example from the Ubuntu packages python3-yaml and python3-jsonschema.

Three checks:
  yaml    PyYAML reads each accepted plan and each example plan without its own type rules (BaseLoader). The types of the
          YAML profile are applied to its nodes here. The result must be the tree of this program.
  tree    jsonschema checks the trees of this program. It must accept an accepted plan and refuse a plan that the contract
          refuses.
  file    jsonschema checks the same files as another tool reads them: JSON with Python, YAML with the YAML 1.1 types of
          PyYAML. The example documents are checked here too.

A difference that we want is a line in oracles-known.tsv. A line that no longer applies is an error. A file that the YAML
profile refuses has no tree and no schema check: a schema does not see bytes or YAML.

Exit code 0: all checks passed. 1: a check failed.
"""

import importlib.metadata
import json
import pathlib
import re
import sys

import jsonschema
import yaml

ROOT = pathlib.Path(__file__).resolve().parent.parent
PLANS = ROOT / "tests" / "LocalAgent.Tests" / "fixtures" / "plans"
CONTRACT_CODES = {
    "plan.unsupported_version", "plan.unknown_field", "plan.missing_field",
    "plan.wrong_type", "plan.length", "plan.pattern",
}
INTEGER = re.compile(r"-?(0|[1-9][0-9]*)")

failures = []
differences = set()
counts = {"yaml": 0, "tree": 0, "file": 0}


def differs(check, name, detail):
    differences.add((check, name))
    if (check, name) not in known:
        failures.append(f"{check} {name}: {detail}")


def validator(schema):
    content = json.loads((ROOT / "schemas" / schema).read_text(encoding="utf-8"))
    jsonschema.Draft202012Validator.check_schema(content)
    return jsonschema.Draft202012Validator(content)


def profile_value(node):
    """The type rules of docs/architecture/contracts.md on a node of the independent parser. A plain scalar has no style."""
    if isinstance(node, yaml.ScalarNode):
        if node.style is None and node.value in ("true", "false"):
            return node.value == "true"
        if node.style is None and INTEGER.fullmatch(node.value):
            return int(node.value)
        return node.value
    if isinstance(node, yaml.SequenceNode):
        return [profile_value(item) for item in node.value]
    pairs = [(key.value, profile_value(value)) for key, value in node.value]
    if len({key for key, _ in pairs}) != len(pairs):
        raise ValueError("duplicate key")
    return dict(pairs)


def same(left, right):
    """Equal with the same types and the same order of keys. For Python, True == 1."""
    if type(left) is not type(right):
        return False
    if isinstance(left, dict):
        return list(left) == list(right) and all(same(left[key], right[key]) for key in left)
    if isinstance(left, list):
        return len(left) == len(right) and all(map(same, left, right))
    return left == right


def tree(trees, group, name):
    path = trees / group / (name + ".json")
    return json.loads(path.read_text(encoding="utf-8")) if path.is_file() else None


def check_yaml(trees, group, path):
    ours = tree(trees, group, path.name)
    if ours is None:
        failures.append(f"yaml {path.name}: there is no tree. Run the unit tests first.")
        return
    counts["yaml"] += 1
    try:
        theirs = profile_value(yaml.compose(path.read_bytes().decode("utf-8"), Loader=yaml.BaseLoader))
    except (yaml.YAMLError, ValueError) as error:
        differs("yaml", path.name, f"PyYAML cannot read it: {type(error).__name__}")
        return
    if not same(ours, theirs):
        differs("yaml", path.name, "another tree")


def check_schema(check, name, instance, accepted):
    counts[check] += 1
    if plan_schema.is_valid(instance) != accepted:
        differs(check, name, "the schema accepts it" if not accepted else "the schema refuses it")


def check_file(path, accepted):
    text = path.read_bytes().decode("utf-8")
    try:
        instance = json.loads(text) if path.suffix == ".json" else yaml.load(text, Loader=yaml.SafeLoader)
    except (yaml.YAMLError, ValueError) as error:
        counts["file"] += 1
        differs("file", path.name, f"the other reader cannot read it: {type(error).__name__}")
        return
    check_schema("file", path.name, instance, accepted)


def main():
    if len(sys.argv) != 2:
        sys.exit("usage: oracles.py TREES")
    trees = pathlib.Path(sys.argv[1])

    accepted = sorted((PLANS / "accepted").iterdir())
    examples = sorted((ROOT / "examples").glob("*.yaml"))
    refused = []
    for line in (PLANS / "refused.tsv").read_text(encoding="utf-8").splitlines():
        if line and not line.startswith("#"):
            name, code = line.split("\t")[:2]
            if code in CONTRACT_CODES:
                refused.append(PLANS / "refused" / name)
    if not (accepted and examples and refused):
        failures.append("the corpus or the examples are missing")

    for group, paths, valid in (("accepted", accepted, True), ("examples", examples, True), ("refused", refused, False)):
        for path in paths:
            if valid:
                check_yaml(trees, group, path)
            ours = tree(trees, group, path.name)
            if ours is None:
                failures.append(f"tree {path.name}: there is no tree. Run the unit tests first.")
            else:
                check_schema("tree", path.name, ours, valid)
            check_file(path, valid)

    for document, schema in (("evidence-record.json", "evidence-record.v1.schema.json"),
                             ("model-analysis.json", "model-analysis.v1.schema.json")):
        counts["file"] += 1
        instance = json.loads((ROOT / "examples" / document).read_text(encoding="utf-8"))
        if not validator(schema).is_valid(instance):
            differs("file", document, "the schema refuses it")

    for check, name in sorted(set(known) - differences):
        failures.append(f"{check} {name}: oracles-known.tsv names a difference that is not there")

    print(f"PyYAML {yaml.__version__}, jsonschema {importlib.metadata.version('jsonschema')}")
    print(f"compared: {counts['yaml']} trees with PyYAML, {counts['tree']} trees and {counts['file']} files with jsonschema")
    print(f"known differences: {len(set(known) & differences)}")
    for failure in failures:
        print("FAIL  " + failure)
    sys.exit(1 if failures else 0)


def read_known():
    lines = (ROOT / "tests" / "oracles-known.tsv").read_text(encoding="utf-8").splitlines()
    entries = [line.split("\t") for line in lines if line and not line.startswith("#")]
    for entry in entries:
        if len(entry) != 3 or entry[0] not in counts or not entry[2].strip():
            sys.exit(f"oracles-known.tsv: a line needs a check, a file and a reason: {entry}")
    result = {(check, name): reason for check, name, reason in entries}
    if len(result) != len(entries):
        sys.exit("oracles-known.tsv: an entry is there twice")
    return result


known = read_known()
plan_schema = validator("diagnostic-plan.v1.schema.json")
main()
