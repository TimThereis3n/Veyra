"""Resolve pinned packages without executing downloads. Shared by build and release."""
from pathlib import Path
import hashlib, os, re, shutil, tarfile, urllib.request, zipfile

ROOT = Path(__file__).resolve().parents[1]
CACHE = Path(os.environ.get("SCRCPY_CACHE", ROOT / "gui/obj/downloads"))
ENGINE = ROOT / "gui/obj/engine/scrcpy-win64-v5.2"
FILES = """adb.exe AdbWinApi.dll AdbWinUsbApi.dll avcodec-63.dll avformat-63.dll
avutil-61.dll disconnected.png libusb-1.0.dll LICENSE.txt scrcpy-server scrcpy.exe
scrcpy.png SDL3.dll swresample-7.dll""".split()
SDK = "10.0.16"

def package(name):
    CACHE.mkdir(parents=True,exist_ok=True)
    if name == 'engine':
        url = 'https://github.com/Genymobile/scrcpy/releases/download/v5.2/scrcpy-win64-v5.2.zip'
        digest = 'f5f70ed1f7fa09577f1b6d79743623bfd52f325c5e4d3c37eec6771d8234e0fa'
    else:
        spec = (ROOT / 'app/deps' / (name+'.sh')).read_text()
        url = re.search('URL="([^"]+)"',spec)[1].replace('$VERSION',re.search(r'VERSION=(\S+)',spec)[1])
        digest = re.search(r'SHA256SUM=(\S+)',spec)[1]
    dest = CACHE / url.split('/')[-1]
    if not dest.exists():
        tmp = dest.with_suffix('.part')
        urllib.request.urlretrieve(url,tmp)
        if hashlib.sha256(tmp.read_bytes()).hexdigest()!=digest: raise ValueError(url)
        tmp.replace(dest)
    if hashlib.sha256(dest.read_bytes()).hexdigest()!=digest: raise ValueError(str(dest))
    return dest

def engine(dest):
    dest.mkdir(exist_ok=True,parents=True)
    with zipfile.ZipFile(package('engine')) as z, zipfile.ZipFile(package('adb_windows')) as adb:
        for name in FILES:
            data = z.read(ENGINE.name+'/'+name)
            if name in FILES[:3] and data != adb.read('platform-tools/'+name):
                raise ValueError(name)
            file = dest / name
            if not file.exists() or file.read_bytes()!=data:
                file.write_bytes(data)

def notices(dest):
    out=dest/'licenses'
    out.mkdir()
    with zipfile.ZipFile(package('adb_windows')) as z:
        (out/'Platform-Tools-NOTICE.txt').write_bytes(z.read('platform-tools/NOTICE.txt'))
    src=out/'source'
    src.mkdir()
    for name,items in {'ffmpeg':['COPYING.LGPLv2.1','LICENSE.md'],'libusb':['COPYING'],
                       'dav1d':['COPYING'],'sdl':['LICENSE.txt']}.items():
        archive=package(name)
        with tarfile.open(archive) as z:
            for item in items:
                entry=next(x for x in z if x.name.count('/')==1 and x.name.endswith('/'+item))
                (out/(name+'-'+item)).write_bytes(z.extractfile(entry).read())
        if name!='sdl':
            shutil.copy2(archive,src)
    shutil.copytree(ROOT/'app/deps',src/'deps',ignore=shutil.ignore_patterns('.gitignore'))
    for name in ['LICENSE.TXT','THIRD-PARTY-NOTICES.TXT']:
        path=Path(os.environ['NUGET_PACKAGES'])/'microsoft.netcore.app.runtime.win-x64'/SDK/name
        shutil.copyfile(path,out/('dotnet-'+name))
    shutil.copyfile(ROOT/'licenses/zlib.txt',out/'zlib.txt')
    shutil.copyfile(ROOT/'licenses/lucide.txt',out/'lucide.txt')

if __name__=='__main__':
    engine(ENGINE)
    for name in ['ffmpeg','libusb','sdl','dav1d']: package(name)
