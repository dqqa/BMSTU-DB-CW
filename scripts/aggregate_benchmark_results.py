#!/usr/bin/env python3

from __future__ import annotations

import argparse
import csv
from collections import defaultdict
from dataclasses import dataclass
from pathlib import Path
from typing import Iterable


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_BENCHMARKS_DIR = ROOT / "src" / "Supermarket" / "Benchmarks" / "bin" / "Debug" / "net10.0" / "artifacts" / "benchmarks"
DEFAULT_OUTPUT_DIR = DEFAULT_BENCHMARKS_DIR / "aggregated"


@dataclass(frozen=True)
class SummaryRow:
    run_label: str
    mode: str
    product_count: int
    measured_iterations: int
    min_ms: float
    q1_ms: float
    median_ms: float
    q3_ms: float
    max_ms: float


@dataclass(frozen=True)
class SampleRow:
    run_label: str
    mode: str
    iteration: int
    product_count: int
    returned_items: int
    elapsed_ms: float


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Aggregate benchmark artifacts into graph-ready CSV files.")
    parser.add_argument(
        "--benchmarks-dir",
        type=Path,
        default=DEFAULT_BENCHMARKS_DIR,
        help="Directory containing benchmark run folders.",
    )
    parser.add_argument(
        "--output-dir",
        type=Path,
        default=DEFAULT_OUTPUT_DIR,
        help="Directory where aggregated CSV files will be written.",
    )
    return parser.parse_args()


def read_summary_rows(benchmarks_dir: Path) -> list[SummaryRow]:
    rows: list[SummaryRow] = []
    for path in sorted(benchmarks_dir.glob("products_*/catalog_benchmark_summary.csv")):
        run_label = path.parent.name
        with path.open("r", encoding="utf-8-sig", newline="") as handle:
            reader = csv.DictReader(handle)
            for raw in reader:
                rows.append(
                    SummaryRow(
                        run_label=run_label,
                        mode=raw["mode"],
                        product_count=int(raw["product_count"]),
                        measured_iterations=int(raw["measured_iterations"]),
                        min_ms=float(raw["min_ms"]),
                        q1_ms=float(raw["q1_ms"]),
                        median_ms=float(raw["median_ms"]),
                        q3_ms=float(raw["q3_ms"]),
                        max_ms=float(raw["max_ms"]),
                    )
                )
    return rows


def read_sample_rows(benchmarks_dir: Path) -> list[SampleRow]:
    rows: list[SampleRow] = []
    for path in sorted(benchmarks_dir.glob("products_*/catalog_benchmark_samples.csv")):
        run_label = path.parent.name
        with path.open("r", encoding="utf-8-sig", newline="") as handle:
            reader = csv.DictReader(handle)
            for raw in reader:
                rows.append(
                    SampleRow(
                        run_label=run_label,
                        mode=raw["mode"],
                        iteration=int(raw["iteration"]),
                        product_count=int(raw["product_count"]),
                        returned_items=int(raw["returned_items"]),
                        elapsed_ms=float(raw["elapsed_ms"]),
                    )
                )
    return rows


def write_long_summary(rows: Iterable[SummaryRow], output_path: Path) -> None:
    with output_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow([
            "run_label",
            "mode",
            "product_count",
            "measured_iterations",
            "min_ms",
            "q1_ms",
            "median_ms",
            "q3_ms",
            "max_ms",
        ])
        for row in sorted(rows, key=lambda x: (x.product_count, x.mode)):
            writer.writerow([
                row.run_label,
                row.mode,
                row.product_count,
                row.measured_iterations,
                f"{row.min_ms:.6f}",
                f"{row.q1_ms:.6f}",
                f"{row.median_ms:.6f}",
                f"{row.q3_ms:.6f}",
                f"{row.max_ms:.6f}",
            ])


def write_long_samples(rows: Iterable[SampleRow], output_path: Path) -> None:
    with output_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow([
            "run_label",
            "mode",
            "iteration",
            "product_count",
            "returned_items",
            "elapsed_ms",
        ])
        for row in sorted(rows, key=lambda x: (x.product_count, x.mode, x.iteration)):
            writer.writerow([
                row.run_label,
                row.mode,
                row.iteration,
                row.product_count,
                row.returned_items,
                f"{row.elapsed_ms:.6f}",
            ])


def write_plot_data(rows: Iterable[SummaryRow], output_path: Path) -> None:
    grouped: dict[int, dict[str, SummaryRow]] = defaultdict(dict)
    for row in rows:
        grouped[row.product_count][row.mode] = row

    with output_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow([
            "product_count",
            "nocache_min_ms",
            "nocache_q1_ms",
            "nocache_median_ms",
            "nocache_q3_ms",
            "nocache_max_ms",
            "cache_min_ms",
            "cache_q1_ms",
            "cache_median_ms",
            "cache_q3_ms",
            "cache_max_ms",
            "speedup_by_median",
        ])

        for product_count in sorted(grouped):
            no_cache = grouped[product_count].get("NoCache")
            cache = grouped[product_count].get("CacheWarm")
            if no_cache is None or cache is None:
                continue

            speedup = no_cache.median_ms / cache.median_ms if cache.median_ms else 0.0
            writer.writerow([
                product_count,
                f"{no_cache.min_ms:.6f}",
                f"{no_cache.q1_ms:.6f}",
                f"{no_cache.median_ms:.6f}",
                f"{no_cache.q3_ms:.6f}",
                f"{no_cache.max_ms:.6f}",
                f"{cache.min_ms:.6f}",
                f"{cache.q1_ms:.6f}",
                f"{cache.median_ms:.6f}",
                f"{cache.q3_ms:.6f}",
                f"{cache.max_ms:.6f}",
                f"{speedup:.6f}",
            ])


def write_boxplot_data(rows: Iterable[SampleRow], output_path: Path) -> None:
    sample_rows = list(rows)
    if not sample_rows:
        return

    target_product_count = max(row.product_count for row in sample_rows)
    target_rows = [row for row in sample_rows if row.product_count == target_product_count]

    with output_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow([
            "run_label",
            "mode",
            "iteration",
            "product_count",
            "returned_items",
            "elapsed_ms",
        ])
        for row in sorted(target_rows, key=lambda x: (x.mode, x.iteration)):
            writer.writerow([
                row.run_label,
                row.mode,
                row.iteration,
                row.product_count,
                row.returned_items,
                f"{row.elapsed_ms:.6f}",
            ])


def main() -> None:
    args = parse_args()
    benchmarks_dir = args.benchmarks_dir.resolve()
    output_dir = args.output_dir.resolve()
    output_dir.mkdir(parents=True, exist_ok=True)

    summary_rows = read_summary_rows(benchmarks_dir)
    sample_rows = read_sample_rows(benchmarks_dir)

    if not summary_rows:
        raise SystemExit(f"No benchmark summary files found in {benchmarks_dir}")

    write_long_summary(summary_rows, output_dir / "catalog_benchmark_summary_all.csv")
    write_long_samples(sample_rows, output_dir / "catalog_benchmark_samples_all.csv")
    write_plot_data(summary_rows, output_dir / "catalog_benchmark_plot_data.csv")
    write_boxplot_data(sample_rows, output_dir / "catalog_benchmark_boxplot_data.csv")

    print(f"Aggregated {len(summary_rows)} summary rows and {len(sample_rows)} samples.")
    print(f"Output directory: {output_dir}")


if __name__ == "__main__":
    main()
