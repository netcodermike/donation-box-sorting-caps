"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert (report["totalAccepted"], report["totalDeferred"]) == (15, 8)
assert [(row["accepted"], row["deferred"], row["deferralReason"]) for row in report["donations"]] == [
    (8, 0, None), (4, 3, "category_cap"), (3, 0, None), (0, 1, "category_cap"),
    (0, 4, "unknown_category")
]
assert {row["name"]: row["remaining"] for row in report["categories"]} == {
    "Books": 0, "Craft kits": 2, "Puzzles": 0
}
assert variant({"categories": [], "donations": []})["totalAccepted"] == 0
assert "repeated" in variant({**sample, "categories": sample["categories"] * 2}, 2)
assert "nonpositive" in variant({**sample, "donations": [{"id": "x", "category": "Books", "quantity": 0}]}, 2)
maximum = 2**63 - 1
extreme = {"categories": [], "donations": [
    {"id": "large", "category": "Books", "quantity": maximum},
    {"id": "extra", "category": "Books", "quantity": 1},
]}
assert variant(extreme, 2)
print("Sample, edge case and invalid input checks passed.")
