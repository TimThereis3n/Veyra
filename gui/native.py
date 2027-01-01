"""Build the win64 GUI client with MinGW, using pinned upstream headers and the official DLLs."""
import concurrent.futures as cf, subprocess as sp, pathlib, re, shutil, os, hashlib, tarfile, urllib.request
P=pathlib.Path
os.chdir(P(__file__).resolve().parent.parent)
b=P('gui/obj/native')
b.mkdir(parents=True, exist_ok=True)
import sys
sys.path.insert(0,str(P('tools').resolve()))
from dependencies import package, ENGINE, engine
dll=ENGINE
engine(dll)
def write(file,txt):
    if not file.exists() or file.read_text()!=txt: file.write_text(txt)
for name,folder in [('ffmpeg','ffmpeg-9.1'),('sdl','SDL-release-3.4.22'),('libusb','libusb-1.0.30')]:
    archive=package(name)
    with tarfile.open(archive) as tar:
        for item in tar:
            if item.isfile() and item.name.endswith('.h'):
                tar.extract(item,b,filter='data')
(b/'libusb-1.0').mkdir(exist_ok=True)
shutil.copyfile(b/'libusb-1.0.30/libusb/libusb.h',b/'libusb-1.0/libusb.h')
write(b/'ffmpeg-9.1/libavutil/avconfig.h','#define AV_HAVE_BIGENDIAN 0\n#define AV_HAVE_FAST_UNALIGNED 1\n')
write(b/'config.h','''#pragma once
#define HAVE_STRDUP 1
#define SCRCPY_VERSION "5.2"
#define PREFIX "."
#define PORTABLE 1
#define DEFAULT_LOCAL_PORT_RANGE_FIRST 27183
#define DEFAULT_LOCAL_PORT_RANGE_LAST 27199
#define HAVE_USB 1
#define HAVE_D3D11VA 1
#define SC_GUI 1
''')
flags=['-std=gnu11','-O2','-DNDEBUG','-D_GNU_SOURCE','-DENABLE_VIRTUAL_TERMINAL_PROCESSING=4','-D_WIN32_WINNT=0x0601','-DWINVER=0x0601','-Iapp/src','-I'+str(b),'-I'+str(b/'ffmpeg-9.1'),'-I'+str(b/'SDL-release-3.4.22/include')]
sources=[P('app')/f for f in re.findall("'(src/[^']+\\.c)'",P('app/meson.build').read_text().split('cc = meson')[0]) if not any(x in f for x in ['unix/','v4l2','vaapi','videotoolbox'])]
sources.append(P('app/src/gui_live.c'))
def run(args):
    out=sp.run(args,capture_output=True)
    if out.returncode: raise RuntimeError(out.stderr.decode(errors='replace')[:2000])
    if out.stderr: print(out.stderr.decode(errors='replace')[:350])
stamp=max(p.stat().st_mtime for p in [P(__file__),b/'config.h',*P('app/src').rglob('*.h')])
def compile(f):
    o=b/(f.as_posix().replace('/','_')+'.o')
    if '--clean' in sys.argv or not o.exists() or o.stat().st_mtime<max(stamp,f.stat().st_mtime):
        run(['gcc',*flags,'-c',f,'-o',o])
    return o
with cf.ThreadPoolExecutor(8) as pool:
    objs=list(pool.map(compile,sources))
run(['windres','-Iapp','-Igui','gui/Veyra.rc','-O','coff','-o',b/'icon.o'])
run(['gcc','-s','-static-libgcc','-o',b/'Veyra.Mirror.exe',*objs,b/'icon.o',*[dll/(i+'.dll') for i in ['SDL3','libusb-1.0','avformat-63','avcodec-63','avutil-61','swresample-7']],'-lws2_32','-lgdi32','-lmingw32'])
print('Built',b/'Veyra.Mirror.exe')

if '--test' in __import__('sys').argv:
    run(['gcc',*flags,'-UNDEBUG','gui/tests/live.c',dll/'SDL3.dll',dll/'avutil-61.dll','-lgdi32','-o',b/'probe.exe'])
    env=dict(os.environ,PATH=str(dll.resolve())+os.pathsep+os.environ['PATH'])
    sp.run([b/'probe.exe'],env=env,check=True)

