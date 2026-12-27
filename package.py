"""Rebuild, run offline checks, then package only reviewed source and player files."""
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import hashlib, os, subprocess, sys

ROOT=Path(__file__).resolve().parent
MOD="Suantou.RaidTuner"
BASENAME="dasuantou-RaidTuner-1.0.0"
SHARED=["README.md","README.en.md","THIRD_PARTY_NOTICES.md","LICENSE.md","TESTING.md"]
SOURCE=SHARED+["BUILD.md",".gitignore","Directory.Build.props","NuGet.Config","package.py",
    "Mod/"+MOD+".csproj","Mod/Metadata.cs","Mod/Rules.cs","Mod/Server.cs","Mod/Hooks.cs","Defaults/config.json","Defaults/boss-spawns.json",
    "Tests/RaidTests.csproj","Tests/Program.cs"]

def write_zip(path, files):
    with ZipFile(path,"w") as z:
        for name,content in sorted(files.items()):
            info=ZipInfo(name, (2026,12,27,0,0,0))
            info.compress_type=ZIP_DEFLATED
            info.create_system=3
            info.external_attr=0o100644 << 16
            z.writestr(info,content)
    with ZipFile(path) as z:
        if z.testzip() is not None or set(z.namelist())!=set(files):
            raise RuntimeError("Archive integrity check failed")

def digest(data):
    return hashlib.sha256(data).hexdigest()

def main():
    if len(sys.argv)!=2: raise SystemExit("python package.py PATH_TO_SPT_RUNTIME")
    runtime=Path(sys.argv[1]).resolve(strict=True)
    database=runtime/"SPT_Data"
    flags=["-c","Release","-p:SptRuntime="+str(runtime)]
    env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT="1")
    subprocess.run(["dotnet","build","Mod",*flags],cwd=ROOT,env=env,check=True)
    subprocess.run(["dotnet","run","--project","Tests",*flags,"--",str(database),str(ROOT/"Defaults")],cwd=ROOT,env=env,check=True)
    dst=ROOT/"dist"
    dst.mkdir(exist_ok=True)
    source={f:(ROOT/f).read_bytes() for f in SOURCE}
    if b"Suantou.RaidTuner License 1.0" not in source["LICENSE.md"]:
        raise ValueError("Check license")
    prefix="SPT_Runtime/user/mods/"+MOD+"/"
    dll=MOD+".dll"
    binary=(ROOT/"Mod/bin/Release/net10.0"/dll).read_bytes()
    player={prefix+f:source[f] for f in SHARED}
    for f in ("config.json","boss-spawns.json"): player[prefix+f]=source["Defaults/"+f]
    player[prefix+dll]=binary
    p=dst/(BASENAME+".zip")
    s=dst/(BASENAME+"-Source.zip")
    write_zip(p,player)
    write_zip(s,source)
    hashes="".join(f"{digest(f.read_bytes())}  {f.name}\n" for f in (p,s))
    hashes+=f"{digest(binary)}  {prefix+dll}\n"
    (dst/"SHA256.txt").write_text(hashes,encoding="utf-8",newline="\n")
    print(hashes)

if __name__=="__main__":main()
