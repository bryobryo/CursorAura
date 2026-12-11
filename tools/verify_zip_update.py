"""Offline end-to-end ZIP helper test. Builds a minimal future-version fixture in TEMP."""
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import uuid
import zipfile

ROOT = Path(__file__).resolve().parents[1]
FILES = ['CursorAura.exe', 'CursorAura.exe.config', 'Restore-Cursor.cmd', 'README.txt', 'LICENSE', 'NOTICE'] + ['licenses/'+n for n in ['07-notice.txt','08-notice.txt','09-notice.txt','10-notice.txt','GPL-3.txt','LGPL-3.txt']]

def run():
    assert (ROOT/'CursorAura.exe').is_file(), 'Build the project first'
    with tempfile.TemporaryDirectory(prefix='CursorAura-update-integration-') as folder:
        root=Path(folder).resolve()
        assert root.parent == Path(tempfile.gettempdir()).resolve()
        target=root/'installed'; target.mkdir()
        candidate=root/'candidate'; candidate.mkdir()
        fixture=candidate/'Fixture.cs'
        fixture.write_text('using System; using System.IO; using System.Reflection; [assembly:AssemblyVersion("0.10.3.0")] static class Fixture { static void Main() {File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"started.txt"),"0.10.3");} }',encoding='utf-8')
        compiler=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        subprocess.run([str(compiler),'/nologo','/target:winexe','/out:'+str(candidate/'CursorAura.exe'),str(fixture)],check=True,capture_output=True)
        old=(ROOT/'CursorAura.exe').read_bytes()
        (target/'CursorAura.exe').write_bytes(old)
        (target/'CursorAura.exe.config').write_text('old config',encoding='utf-8')
        (target/'user-data.txt').write_text('keep',encoding='utf-8')
        stage=target/('.cursoraura-update-'+uuid.uuid4().hex); stage.mkdir()
        helper=stage/'CursorAura.Update.exe'; helper.write_bytes(old)
        shutil.copyfile(ROOT/'CursorAura.exe.config',stage/'CursorAura.Update.exe.config')
        payload=stage/'payload.zip'
        expected={}
        with zipfile.ZipFile(payload,'w',zipfile.ZIP_DEFLATED) as archive:
            for name in FILES:
                if name=='CursorAura.exe': data=(candidate/'CursorAura.exe').read_bytes()
                elif name=='CursorAura.exe.config': data=(ROOT/name).read_bytes()
                else: data=('new '+name).encode()
                expected[name]=data
                archive.writestr(name,data)
        digest=hashlib.sha256(payload.read_bytes()).hexdigest()
        result=subprocess.run([str(helper),'--install-update','2147483647','0','0.10.3',digest,str(payload.stat().st_size),'zip'],capture_output=True,text=True,timeout=20)
        assert result.returncode==0,(result.stdout,result.stderr)
        deadline=time.monotonic()+8
        while not (target/'started.txt').exists():
            assert time.monotonic()<deadline, 'Replacement application did not start'
            time.sleep(.05)
        assert (target/'started.txt').read_text()=='0.10.3'
        for name,data in expected.items(): assert (target/name).read_bytes()==data,name
        backups=list(target.glob('CursorAura-backup-*')); assert len(backups)==1
        assert (backups[0]/'CursorAura.exe').read_bytes()==old
        assert (backups[0]/'CursorAura.exe.config').read_text()=='old config'
        assert (stage/'completed').read_text()=='1'
        assert (target/'user-data.txt').read_text()=='keep'
        # Confirm the fixture has released its executable before TemporaryDirectory cleanup.
        deadline=time.monotonic()+3
        while True:
            try:
                with (target/'CursorAura.exe').open('ab'): pass
                break
            except PermissionError:
                assert time.monotonic()<deadline
                time.sleep(.05)
        print('PASS actual helper: verified ZIP, full-file replacement, backup, future-version restart and preserved user data')

if __name__=='__main__': run()
