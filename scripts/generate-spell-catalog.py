#!/usr/bin/env python3
"""Build the experimental spell index from a pinned ao-bin-dumps XML, preserving document order."""
import argparse
import gzip
import hashlib
import json
from pathlib import Path
import urllib.request
import xml.etree.ElementTree as ET

parser = argparse.ArgumentParser()
parser.add_argument('--revision', default='d277a5cf8a76535f1dccadbf35b36350ae2665aa')
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
url = f'https://raw.githubusercontent.com/ao-data/ao-bin-dumps/{args.revision}/spells.xml'
data = urllib.request.urlopen(url, timeout=120).read()
names = json.load(gzip.open(root / 'AlbionDataAvalonia/ReferenceData/en-US.json.gz'))
entries = []
for element in ET.fromstring(data):
    if element.tag == 'colortag':
        continue
    if element.tag not in {'passivespell', 'activespell', 'togglespell'}:
        raise ValueError(f'Unexpected spell element {element.tag}; refusing to shift indexes')
    unique = element.attrib.get('uniquename', '')
    if not unique:
        raise ValueError('Missing unique name; refusing to shift indexes')
    key = element.attrib.get('namelocatag', f'@SPELLS_{unique}').lstrip('@').lower()
    name = names.get(key, unique)
    for _ in range(2 if element.tag == 'activespell' and element.find('channelingspell') is not None else 1):
        entries.append({'Id': len(entries), 'UniqueName': unique, 'Name': name})
result = {'Source': url, 'Sha256': hashlib.sha256(data).hexdigest(), 'Entries': entries}
target = root / 'AlbionDataAvalonia/ReferenceData/spell-catalog.json.gz'
with target.open('wb') as output:
    output.write(gzip.compress(json.dumps(result, ensure_ascii=False, separators=(',', ':')).encode(), mtime=0))
print(f'{len(entries)} indexed entries; {target.stat().st_size} compressed bytes')
