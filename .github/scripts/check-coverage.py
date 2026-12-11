import pathlib
import re
import sys
import xml.etree.ElementTree as ET


def verify(directory):
    reports = sorted(pathlib.Path(directory).rglob('coverage.cobertura.xml'))
    if len(reports) != 1:
        raise ValueError(f'Expected one fresh Cobertura report, found {len(reports)}')

    root = ET.parse(reports[0]).getroot()
    packages = root.findall("./packages/package[@name='SpaceBattle.Lib']")
    if len(packages) != 1:
        raise ValueError(f'Expected one SpaceBattle.Lib package, found {len(packages)}')

    lines = packages[0].findall('./classes/class/lines/line')
    hits = [int(line.attrib['hits']) for line in lines]
    branches_covered = branches_valid = 0
    for line in lines:
        if line.get('branch', '').lower() == 'true':
            counts = re.search(r'\((\d+)/(\d+)\)$', line.attrib['condition-coverage'])
            if not counts:
                raise ValueError(f'Invalid branch counts on line {line.attrib["number"]}')
            covered, valid = map(int, counts.groups())
            if not 0 <= covered <= valid or valid == 0:
                raise ValueError(f'Invalid branch counts: {covered}/{valid}')
            branches_covered += covered
            branches_valid += valid

    lines_covered = sum(hit > 0 for hit in hits)
    print(f'SpaceBattle.Lib: Line {lines_covered}/{len(lines)}, Branch {branches_covered}/{branches_valid}')
    return bool(lines and branches_valid and lines_covered == len(lines) and branches_covered == branches_valid)


if __name__ == '__main__':
    try:
        sys.exit(0 if verify(sys.argv[1]) else 1)
    except (IndexError, KeyError, OSError, ValueError, ET.ParseError) as error:
        sys.exit(f'Coverage check failed: {error}')