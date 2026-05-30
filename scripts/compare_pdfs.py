#!/usr/bin/env python3

from __future__ import annotations

import argparse
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Compare two PDF files and print similarity percentages.")
    parser.add_argument("first_pdf", type=Path, help="Path to the first PDF file.")
    parser.add_argument("second_pdf", type=Path, help="Path to the second PDF file.")
    parser.add_argument(
        "--shingle-size",
        type=int,
        default=5,
        help="Number of words in each shingle. Default: 5.",
    )
    return parser.parse_args()


def ensure_pdftotext_installed() -> None:
    if shutil.which("pdftotext") is None:
        raise SystemExit("pdftotext not found. Install poppler-utils first.")


def pdf_to_text(pdf_path: Path) -> str:
    with tempfile.TemporaryDirectory() as tmp_dir:
        output_path = Path(tmp_dir) / "out.txt"
        subprocess.run(
            ["pdftotext", str(pdf_path), str(output_path)],
            check=True,
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
        )
        return output_path.read_text(encoding="utf-8", errors="ignore")


def normalize_text(text: str) -> list[str]:
    text = text.lower().replace("ё", "е")
    text = re.sub(r"[^a-zа-я0-9\s]+", " ", text)
    text = re.sub(r"\s+", " ", text).strip()
    if not text:
        return []
    return text.split(" ")


def build_shingles(words: list[str], size: int) -> set[tuple[str, ...]]:
    if size <= 0:
        raise ValueError("Shingle size must be positive.")
    if len(words) < size:
        return set()
    return {tuple(words[index:index + size]) for index in range(len(words) - size + 1)}


def percentage(value: float) -> str:
    return f"{value * 100:.2f}%"


def main() -> None:
    args = parse_args()
    ensure_pdftotext_installed()

    if not args.first_pdf.exists():
        raise SystemExit(f"File not found: {args.first_pdf}")
    if not args.second_pdf.exists():
        raise SystemExit(f"File not found: {args.second_pdf}")

    first_words = normalize_text(pdf_to_text(args.first_pdf))
    second_words = normalize_text(pdf_to_text(args.second_pdf))

    first_shingles = build_shingles(first_words, args.shingle_size)
    second_shingles = build_shingles(second_words, args.shingle_size)

    if not first_shingles or not second_shingles:
        raise SystemExit("Not enough text to compare after normalization.")

    intersection = first_shingles & second_shingles
    union = first_shingles | second_shingles

    jaccard = len(intersection) / len(union)
    overlap = len(intersection) / min(len(first_shingles), len(second_shingles))

    print(f"Shingle size: {args.shingle_size}")
    print(f"Similarity (Jaccard): {percentage(jaccard)}")
    print(f"Overlap coefficient: {percentage(overlap)}")


if __name__ == "__main__":
    try:
        main()
    except subprocess.CalledProcessError:
        print("Failed to extract text from PDF.", file=sys.stderr)
        raise SystemExit(1)
