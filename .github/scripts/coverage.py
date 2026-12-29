"""Prints line coverage per assembly from Cobertura reports and fails when one falls below its floor."""
import argparse
import os
import sys
import xml.etree.ElementTree as ET


def percent(covered, total):
    return 100 * covered / total if total else 100


def parse_override(text):
    name, _, pct = text.rpartition('=')
    if not name:
        raise argparse.ArgumentTypeError(f"expected <Assembly>=<pct>, got '{text}'")
    return name, float(pct)


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('reports', nargs='+', help='Cobertura report files')
    parser.add_argument('--floor', type=float, default=98, help='minimum line coverage per assembly, in percent')
    parser.add_argument('--override', action='append', default=[], type=parse_override, metavar='ASSEMBLY=PCT',
                        help='floor for one assembly instead of --floor (repeatable)')
    return parser.parse_args()


def collect(reports):
    assemblies = {}
    for report in reports:
        for package in ET.parse(report).getroot().iter('package'):
            lines = assemblies.setdefault(package.get('name'), {})
            for cls in package.iter('class'):
                for line in cls.iter('line'):
                    key = (cls.get('filename'), line.get('number'))
                    lines[key] = lines.get(key, False) or int(line.get('hits')) > 0
    return assemblies


def render(assemblies, floors, default_floor):
    console = []
    table = ["| Assembly | Lines | Coverage | Floor | Status |", "|---|---|---|---|---|"]
    failed = False
    all_covered = all_total = 0
    for name, lines in assemblies.items():
        covered, total = sum(lines.values()), len(lines)
        rate, floor = percent(covered, total), floors.get(name, default_floor)
        below = rate < floor
        failed |= below
        all_covered += covered
        all_total += total
        console.append(f"{'FAIL' if below else 'ok  '} {name:40} {covered}/{total} lines ({rate:.1f}%, floor {floor:g}%)")
        table.append(f"| {name} | {covered}/{total} | {rate:.1f}% | {floor:g}% | {'FAIL' if below else 'ok'} |")

    overall = percent(all_covered, all_total)
    console.append(f"Overall: {all_covered}/{all_total} lines ({overall:.1f}%)")
    table.append(f"| **Overall** | {all_covered}/{all_total} | {overall:.1f}% | | |")
    return console, table, failed


def write_summary(table):
    summary = os.environ.get('GITHUB_STEP_SUMMARY')
    if summary:
        with open(summary, 'a') as out:
            out.write("### Line coverage\n\n" + "\n".join(table) + "\n")


def main():
    args = parse_args()
    floors = dict(args.override)
    assemblies = collect(args.reports)

    unknown = sorted(set(floors) - set(assemblies))
    if unknown:
        sys.exit(f"--override names no assembly in the reports: {', '.join(unknown)} (found: {', '.join(sorted(assemblies))})")

    console, table, failed = render(assemblies, floors, args.floor)
    print("\n".join(console))
    write_summary(table)
    sys.exit(1 if failed else 0)


if __name__ == '__main__':
    main()
