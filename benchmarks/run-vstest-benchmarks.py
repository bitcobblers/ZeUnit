#!/usr/bin/env python3
import json
import os
import re
import statistics
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT_PATH = Path("/tmp/zeunit-bench-vstest.json")

PROJECTS = {
    "ZeUnit": "benchmarks/Benchmarks.ZeUnit/Benchmarks.ZeUnit.csproj",
    "xUnit": "benchmarks/Benchmarks.XUnit/Benchmarks.XUnit.csproj",
    "NUnit": "benchmarks/Benchmarks.NUnit/Benchmarks.NUnit.csproj",
}

CATEGORIES = [
    "SimpleTests",
    "ParameterizedTests",
    "AsyncTests",
    "ConcurrencyTests",
    "DiCompositionTests",
    "MockingTests",
    "FileBindingTests",
    "LifecycleAndOrderingTests",
]

WARMUP_RUNS = 2
MEASURED_RUNS = 5


def run_dotnet_test(csproj: str, extra_args: list[str]) -> tuple[float, str]:
    cmd = ["dotnet", "test", csproj, "-c", "Release", "--no-restore", "--no-build", *extra_args]
    t0 = time.perf_counter()
    proc = subprocess.run(
        cmd,
        cwd=ROOT,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        check=False,
    )
    elapsed_ms = (time.perf_counter() - t0) * 1000.0
    if proc.returncode != 0:
        raise RuntimeError(
            f"Command failed ({proc.returncode}): {' '.join(cmd)}\n{proc.stdout}"
        )
    return elapsed_ms, proc.stdout


def extract_summary(output: str) -> str:
    for line in reversed(output.splitlines()):
        if "Passed!" in line or "Total tests" in line or "Failed:" in line:
            return line.strip()
    return ""


def measure(csproj: str, extra_args: list[str]) -> dict:
    for _ in range(WARMUP_RUNS):
        run_dotnet_test(csproj, extra_args)

    samples = []
    last_out = ""
    for _ in range(MEASURED_RUNS):
        ms, out = run_dotnet_test(csproj, extra_args)
        samples.append(round(ms, 2))
        last_out = out

    return {
        "min_ms": round(min(samples), 2),
        "median_ms": round(statistics.median(samples), 2),
        "mean_ms": round(statistics.mean(samples), 2),
        "max_ms": round(max(samples), 2),
        "stddev_ms": round(statistics.stdev(samples), 2) if len(samples) > 1 else 0.0,
        "samples_ms": samples,
        "summary": extract_summary(last_out),
    }


def main() -> int:
    scenarios = [("Discovery", ["--list-tests"]), ("FullSuite", [])]
    scenarios.extend((cat, ["--filter", f"FullyQualifiedName~{cat}"]) for cat in CATEGORIES)

    results = {"warmup": WARMUP_RUNS, "iterations": MEASURED_RUNS, "scenarios": {}}

    for name, args in scenarios:
        print(f"=== VSTest Scenario: {name} ===", flush=True)
        row = {}
        for fw, proj in PROJECTS.items():
            stats = measure(proj, args)
            row[fw] = stats
            print(
                f"  {fw:<8} median={stats['median_ms']:8.1f} ms  "
                f"mean={stats['mean_ms']:8.1f} ms  min={stats['min_ms']:8.1f} ms  [{stats['summary']}]",
                flush=True,
            )
        results["scenarios"][name] = row

    OUT_PATH.write_text(json.dumps(results, indent=2))
    print(f"\nSaved VSTest benchmark JSON to {OUT_PATH}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
