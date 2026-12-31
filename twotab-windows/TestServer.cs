using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TwoTabDJ;

// Test-only loopback fixture server, with byte ranges for real browser seeking.
sealed class TestServer : IDisposable
{
    readonly TcpListener listener=new(IPAddress.Loopback,0);
    readonly CancellationTokenSource stop=new();
    readonly string folder;
    public string Url {get;}
    public TestServer(string folder)
    {
        this.folder=folder;listener.Start();Url=$"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/watch.html?v=local-test";
        _=Accept();
    }
    async Task Accept()
    {
        try{while(!stop.IsCancellationRequested){var client=await listener.AcceptTcpClientAsync(stop.Token);_=Serve(client);}}catch(OperationCanceledException){}catch(SocketException){}
    }
    async Task Serve(TcpClient client)
    {
        using(client)
        try
        {
            var stream=client.GetStream();using var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);
            var line=await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5));if(line==null)return;
            var parts=line.Split(' ');if(parts.Length<2)return;
            var path=parts[1].Split('?')[0];string? range=null;
            File.AppendAllText(Path.Combine(Program.TestPath,"fixture-requests.txt"),DateTime.UtcNow.ToString("O")+" "+path+"\n");
            while(!string.IsNullOrEmpty(line=await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5))))if(line.StartsWith("Range: bytes=",StringComparison.OrdinalIgnoreCase))range=line[13..];
            if(path!="/rise.html"&&path!="/rise.wav"&&path!="/bass.html"&&path!="/bass.wav"&&path!="/fast.html"&&path!="/fast.wav"&&path!="/dense.html"&&path!="/dense.wav"&&path!="/watch.html"&&path!="/test.wav"&&path!="/noise.html"&&path!="/noise.wav"&&path!="/limit.html"&&path!="/limit.wav") { await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));return; }
            var data=await File.ReadAllBytesAsync(Path.Combine(folder,path[1..]));
            int start=0,end=data.Length-1;bool partial=false;
            if(range!=null){var r=range.Split('-');if(int.TryParse(r[0],out int n)){start=Math.Clamp(n,0,end);partial=true;}if(r.Length>1&&int.TryParse(r[1],out int e))end=Math.Clamp(e,start,end);}
            var type=path.EndsWith("wav")?"audio/wav":"text/html; charset=utf-8";
            var header=$"HTTP/1.1 {(partial?"206 Partial Content":"200 OK")}\r\nContent-Type: {type}\r\nContent-Length: {end-start+1}\r\nAccept-Ranges: bytes\r\nConnection: close\r\n";
            if(partial)header+=$"Content-Range: bytes {start}-{end}/{data.Length}\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(header+"\r\n"));await stream.WriteAsync(data.AsMemory(start,end-start+1));
        }
        catch(IOException){}catch(TimeoutException){}
    }
    public void Dispose(){stop.Cancel();listener.Stop();stop.Dispose();}
}

