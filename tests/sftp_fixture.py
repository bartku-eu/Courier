"""Loopback-only disposable SFTP integration fixture. Run with uv run --with paramiko==5.1.0 --python 3.13 python tests/sftp_fixture.py."""
import errno, hashlib, os, pathlib, posixpath, secrets, socket, stat, subprocess, tempfile, threading, time
import paramiko
import struct
from paramiko.sftp import CMD_INIT, CMD_VERSION, _VERSION

class TestSftpServer(paramiko.SFTPServer):
    def _send_server_version(self):
        kind,data=self._read_packet()
        if kind!=CMD_INIT: raise paramiko.SFTPError("Incompatible SFTP protocol")
        version=struct.unpack(">I",data[:4])[0]
        msg=paramiko.Message(); msg.add_int(_VERSION)
        if not (self.server.root.parent/"no-posix").exists(): msg.add("posix-rename@openssh.com","1")
        self._send_packet(CMD_VERSION,msg); return version

class Handle(paramiko.SFTPHandle):
    def write(self,offset,data):
        if getattr(self,"slow",False): time.sleep(.03)
        return super().write(offset,data)
    def stat(self):
        return paramiko.SFTPAttributes.from_stat(os.fstat(self.readfile.fileno() if hasattr(self,'readfile') else self.writefile.fileno()))
    def chattr(self, attr):
        return paramiko.SFTP_OK

class Files(paramiko.SFTPServerInterface):
    def __init__(self, server, *args, root, **kwargs):
        super().__init__(server,*args,**kwargs); self.root=pathlib.Path(root)
    def path(self,p):
        p=posixpath.normpath('/'+p.lstrip('/')); result=self.root.joinpath(*pathlib.PurePosixPath(p).parts[1:])
        if not result.resolve().is_relative_to(self.root.resolve()): raise PermissionError('Outside test root')
        return str(result)
    def canonicalize(self,p): return posixpath.normpath('/'+p.lstrip('/'))
    def list_folder(self,p):
        try:
            result=[]
            for item in os.scandir(self.path(p)):
                a=paramiko.SFTPAttributes.from_stat(item.stat(follow_symlinks=False)); a.filename=item.name; result.append(a)
            if self.canonicalize(p)=='/':
                link=paramiko.SFTPAttributes(); link.filename='virtual-link'; link.st_mode=stat.S_IFLNK | 0o777; link.st_size=0; link.st_mtime=0; link.st_atime=0; result.append(link)
            return result
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def stat(self,p):
        try: return paramiko.SFTPAttributes.from_stat(os.stat(self.path(p)))
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def lstat(self,p):
        try: return paramiko.SFTPAttributes.from_stat(os.lstat(self.path(p)))
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def open(self,p,flags,attr):
        try:
            if p.endswith("/forbidden.txt"): return paramiko.SFTP_PERMISSION_DENIED
            fd=os.open(self.path(p),flags | getattr(os,'O_BINARY',0),0o600)
            mode='r+b' if flags & os.O_RDWR else ('wb' if flags & os.O_WRONLY else 'rb')
            stream=os.fdopen(fd,mode); handle=Handle(flags); handle.slow=(self.root.parent/"slow").exists()
            if not flags & os.O_WRONLY: handle.readfile=stream
            if flags & (os.O_WRONLY | os.O_RDWR): handle.writefile=stream
            return handle
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def mkdir(self,p,attr):
        try: os.mkdir(self.path(p)); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def rmdir(self,p):
        try: os.rmdir(self.path(p)); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def remove(self,p):
        try: os.remove(self.path(p)); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def rename(self,a,b):
        try:
            target=self.path(b)
            if os.path.exists(target): return paramiko.SFTP_FAILURE
            os.rename(self.path(a),target); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def posix_rename(self,a,b):
        try: os.replace(self.path(a),self.path(b)); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)
    def chattr(self,p,attr):
        try: paramiko.SFTPServer.set_file_attr(self.path(p),attr); return paramiko.SFTP_OK
        except OSError as e: return paramiko.SFTPServer.convert_errno(e.errno)

class Auth(paramiko.ServerInterface):
    def __init__(self,password,key): self.password=password; self.key=key
    def get_allowed_auths(self,username): return 'password,publickey'
    def check_auth_password(self,username,password): return paramiko.AUTH_SUCCESSFUL if username=='courier-test' and secrets.compare_digest(password,self.password) else paramiko.AUTH_FAILED
    def check_auth_publickey(self,username,key): return paramiko.AUTH_SUCCESSFUL if username=='courier-test' and key==self.key else paramiko.AUTH_FAILED
    def check_channel_request(self,kind,chanid): return paramiko.OPEN_SUCCEEDED if kind=='session' else paramiko.OPEN_FAILED_ADMINISTRATIVELY_PROHIBITED

def main():
    workspace=pathlib.Path(__file__).resolve().parents[1]
    with tempfile.TemporaryDirectory(prefix='courier-sftp-') as tmp:
        fixture=pathlib.Path(tmp); root=fixture/'files'; root.mkdir(); (root/'seed.txt').write_text('isolated SFTP fixture',encoding='utf8'); (root/'forbidden.txt').write_text('inaccessible fixture file',encoding='utf8')
        host=paramiko.RSAKey.generate(2048); changed=paramiko.RSAKey.generate(2048); user=paramiko.ECDSAKey.generate(bits=256)
        password=secrets.token_urlsafe(28); phrase=secrets.token_urlsafe(28); user_key=fixture/'id_test'; user.write_private_key_file(str(user_key),password=phrase)
        listener=socket.socket(); listener.bind(('127.0.0.1',0)); listener.listen(8); listener.settimeout(.2); port=listener.getsockname()[1]
        stop=threading.Event(); transports=[]
        def serve(client):
            transport=paramiko.Transport(client); transports.append(transport)
            try:
                transport.add_server_key(changed if (fixture/'rotate').exists() else host)
                transport.set_subsystem_handler('sftp',TestSftpServer,Files,root=str(root))
                transport.start_server(server=Auth(password,user))
                while transport.is_active() and not stop.wait(.05):
                    if (fixture/"drop-all").exists(): break
            except (EOFError,OSError,paramiko.SSHException): pass
            finally: transport.close()
        def accept():
            while not stop.is_set():
                try: client,_=listener.accept()
                except socket.timeout: continue
                except OSError: break
                threading.Thread(target=serve,args=(client,),daemon=True).start()
        thread=threading.Thread(target=accept,daemon=True); thread.start()
        env=os.environ.copy(); env.update(COURIER_TEST_PORT=str(port),COURIER_TEST_SECRET=password,COURIER_TEST_PHRASE=phrase,COURIER_TEST_KEY=str(user_key),COURIER_TEST_ROOT=str(fixture))
        print(f'Isolated loopback SFTP fixture: 127.0.0.1:{port}',flush=True)
        try: return subprocess.call(['dotnet','run','--project',str(workspace/'tests/Courier.SftpSmoke'),'-c','Release'],cwd=workspace,env=env)
        finally:
            stop.set(); listener.close()
            for transport in transports: transport.close()
            thread.join(timeout=2)
if __name__=='__main__': raise SystemExit(main())
