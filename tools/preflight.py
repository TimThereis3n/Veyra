"""Offline checks for the public source tree. Run before compiling or making an archive."""
import argparse
import hashlib
import os
from pathlib import Path
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
EXCLUDED = {'.git', '.vs', '.idea', '.vscode', '.gradle', '__pycache__', 'artifacts',
            'gui/bin', 'gui/obj', 'gui/publish', 'gui/tests/MotionProbe/bin',
            'gui/tests/MotionProbe/obj', 'app/deps/work', 'release/work', 'release/output',
            'server/build', 'build', 'dist'}
SUFFIXES = set('c java h md sh cs png svg txt gradle build yml py ps1 json properties bat manifest rc ico desktop xml csproj aidl 1 vbs jpg gif jar xaml pro'.split())
SPECIAL = {'.gitattributes', '.gitignore', 'bump_version', 'gradlew', 'LICENSE', 'run',
           'app/data/bash-completion/scrcpy', 'app/data/zsh-completion/_scrcpy',
           'app/deps/.gitignore', 'app/deps/README', 'app/deps/_init', 'gui/.gitignore',
           'release/.gitignore', 'release/build_common', 'server/.gitignore'}
SECRET = re.compile(rb'-----BEGIN (?:RSA |OPENSSH |EC |DSA )?PRIVATE KEY-----|gh[pousr]_[a-zA-Z0-9]{30,}|github_pat_[a-zA-Z0-9_]{40,}|AKIA[A-Z0-9]{16}|AIza[0-9A-Za-z_-]{35}|xox[baprs]-[A-Za-z0-9-]{20,}')
PRIVATE = re.compile(rb'(?i)[a-z]:[\\/]+(?:users[\\/]+(?!Private[\\/]|Public[\\/])|ai[\\/]+tools[\\/])')


def collect():
    files = {}
    for folder, dirs, names in os.walk(ROOT):
        for name in dirs[:] + names:
            path = Path(folder) / name
            rel = path.relative_to(ROOT).as_posix()
            if rel in EXCLUDED or name == '__pycache__':
                if name in dirs:
                    dirs.remove(name)
                continue
            if path.is_symlink() or getattr(path.stat(), 'st_file_attributes', 0) & 0x400:
                raise ValueError('Unexpected link: ' + rel)
            if name in dirs:
                continue
            if rel == '.git':
                continue
            if (rel not in SPECIAL and path.suffix[1:] not in SUFFIXES) or name in (
                    'settings.json', 'local.properties', 'adbkey', 'adbkey.pub') or name.startswith('.env'):
                raise ValueError('Review unexpected file: ' + rel)
            data = path.read_bytes()
            if path.suffix not in {'.png', '.ico', '.jpg', '.gif', '.jar'}:
                try:
                    data.decode('utf-8')
                except UnicodeDecodeError as exc:
                    raise ValueError(f'Invalid UTF-8 in {rel} at byte {exc.start}') from exc
            if SECRET.search(data) or PRIVATE.search(data):
                raise ValueError('Review possible sensitive data: ' + rel)
            if path.suffix == '.jar' and (rel != 'gradle/wrapper/gradle-wrapper.jar' or
                    hashlib.sha256(data).hexdigest() != '1cef53de8dc192036e7b0cc47584449b0cf570a00d560bfaa6c9eabe06e1fc06'):
                raise ValueError('Review binary: ' + rel)
            files[rel] = data
    return files


def check(files):
    version = re.search(rb'<Version>([^<]+)</Version>', files['gui/Veyra.csproj'])[1].decode()
    if not re.fullmatch(r'\d+\.\d+\.\d+(?:-beta\.[1-9]\d*)?', version):
        raise ValueError('Unexpected version')
    for lang in ['README.md', 'README.zh-CN.md']:
        for base in ['', 'docs/portable/']:
            text = files[base + lang].decode('utf8')
            if 'Veyra-' + version + '-win-x64.zip' not in text:
                raise ValueError('Outdated package name: ' + base + lang)
            anchors = {x.strip().lower().replace(' ', '-') for x in re.findall(r'^## (.+)$', text, re.M)}
            for link in re.findall(r'(?:href="|src="|\]\()([^")]+)', text):
                if link.startswith('https://'):
                    continue
                if link.startswith('#') and link[1:] in anchors:
                    continue
                if link not in files or (base and link.startswith('docs/') and link != 'docs/Veyra.png'):
                    raise ValueError('Broken reference in ' + base + lang + ': ' + link)
    for name in ['SECURITY.md', 'CONTRIBUTING.md', 'CODE_OF_CONDUCT.md', 'LICENSE',
                 'THIRD_PARTY_NOTICES.md', 'UPSTREAM.md', 'CHANGELOG.md', 'docs/media/windows.svg']:
        if not files[name]:
            raise ValueError(name)
    if version.encode() not in files['docs/media/windows.svg'] or ('## ' + version).encode() not in files['CHANGELOG.md']:
        raise ValueError('Version metadata mismatch')
    for marker in ('gui/Veyra.rc', 'gui/Checks.cs', 'gui/README.md'):
        if version.encode() not in files[marker]:
            raise ValueError('Version mismatch: ' + marker)
    return version


def archive(files, version, dest):
    dest.mkdir(parents=True, exist_ok=True)
    prefix = f'Veyra-{version}'
    path = dest / (prefix + '-source.zip')
    with zipfile.ZipFile(path, 'x', zipfile.ZIP_DEFLATED) as out:
        for name, data in sorted(files.items()):
            entry = zipfile.ZipInfo(prefix + '/' + name)
            entry.create_system = 3
            executable = name.endswith('.sh') or name in {'gradlew', 'run', 'bump_version'}
            entry.external_attr = (0o100755 if executable else 0o100644) << 16
            out.writestr(entry, data, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(path) as z:
        if len(z.namelist()) != len(files) or any(z.read(prefix + '/' + n) != d for n, d in files.items()):
            raise ValueError('Source archive verification failed')
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    path.with_suffix('.zip.sha256').write_text(f'{digest}  {path.name}\n', encoding='ascii')
    print('Verified', path.name, digest)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--archive', type=Path)
    args = parser.parse_args()
    files = collect()
    version = check(files)
    print(f'Checked {len(files)} files for Veyra {version}')
    if args.archive:
        archive(files, version, args.archive)
