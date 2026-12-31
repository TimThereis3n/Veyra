"""Assemble a new Windows portable release using only allowlisted inputs."""
from dependencies import ROOT, ENGINE, engine, notices
from pathlib import Path
import sys, subprocess, hashlib, shutil, zipfile, re

dest = Path(sys.argv[1]).resolve()
app = dest/'Veyra.exe'
version = re.search('<Version>([^<]+)',(ROOT/'gui/Veyra.csproj').read_text())[1]
runtime = dest/ENGINE.name
client = runtime/'Veyra.Mirror.exe'
if sys.argv[2]=='--prepare':
    if set(dest.iterdir())!={app}: raise ValueError('Expected a fresh single-file publish directory')
    engine(runtime)
    shutil.copyfile(ROOT/'gui/obj/native/Veyra.Mirror.exe',client)
    shutil.copyfile(ROOT/'gui/Brand/veyra-256.png',runtime/'Veyra.png')
    (dest/'docs').mkdir()
    shutil.copyfile(ROOT/'docs/Veyra.png',dest/'docs/Veyra.png')
    for f in ('LICENSE','THIRD_PARTY_NOTICES.md','UPSTREAM.md'):
        shutil.copyfile(ROOT/f,dest/f)
    # Keep the offline guides independent of the repository's promotional media.
    for f in ('README.md','README.zh-CN.md'):
        shutil.copyfile(ROOT/'docs/portable'/f,dest/f)
    shutil.copyfile(ROOT/'gui/README.md',dest/'Guide.zh-CN.md')
    notices(dest)
    sys.exit(0)
for exe in (client,runtime/'scrcpy.exe'):
    output=subprocess.check_output([exe,'--version'],cwd=runtime,text=True,stderr=subprocess.STDOUT)
    if 'scrcpy 5.2' not in output: raise ValueError(output)
    print(output.strip())
for exe in (app,client):
    b=exe.read_bytes().lower()
    for token in (str(ROOT).lower(),str(Path.home()).lower(),str(Path.cwd()).lower()):
        for enc in ('utf8','utf-16le'):
            if token.encode(enc) in b: raise ValueError('Local build path in '+exe.name)
def digest(f):
    with f.open('rb') as stream: return hashlib.file_digest(stream,'sha256').hexdigest()
files={f.relative_to(dest).as_posix():digest(f) for f in sorted(dest.rglob('*')) if f.is_file()}
for f in files:
    if f.endswith(('.log','.pdb','.key','settings.json','.tmp')): raise ValueError(f)
(dest/'SHA256SUMS').write_text(''.join(h+'  '+f+'\n' for f,h in files.items()),encoding='utf8',newline='\n')
files['SHA256SUMS']=digest(dest/'SHA256SUMS')
release=dest.parent/('Veyra-'+version+'-win-x64.zip')
with zipfile.ZipFile(release,'x',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
    for f in files:
        z.write(dest/f,f,compress_type=zipfile.ZIP_STORED if f.endswith(('.xz','.gz')) else zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(release) as z:
    if set(z.namelist())!=set(files): raise ValueError('archive contents')
    for f,h in files.items():
        with z.open(f) as stream:
            if hashlib.file_digest(stream,'sha256').hexdigest()!=h: raise ValueError(f)
release.with_suffix('.zip.sha256').write_text(digest(release)+'  '+release.name+'\n',encoding='ascii')
print('Archive verified:',len(files),release)
