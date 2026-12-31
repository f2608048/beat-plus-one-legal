using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Concurrent;
using System.Security.Cryptography;
namespace TwoTabDJ;
public sealed class LocalMediaServer : IDisposable
{
    readonly TcpListener listener=new(IPAddress.Loopback,0);
    readonly CancellationTokenSource stop=new();
    readonly ConcurrentDictionary<string,string> files=new();
    public string Origin {get;}
    public string Token {get;}=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    public string Root=>Origin+"/"+Token+"/";
    public string Work {get;}=Path.Combine(Program.TestMode?Program.TestPath:Program.Data,"LocalWork",Guid.NewGuid().ToString("N"));
    public LocalMediaServer(){Directory.CreateDirectory(Work);listener.Start();Origin=$"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";_=Accept();}
    public string Register(string path){path=Path.GetFullPath(path);if(!File.Exists(path))throw new FileNotFoundException("Audio fajl ne postoji.",path);string id=Guid.NewGuid().ToString("N");files[id]=path;return id;}
    public string DeckUrl(string id)=>Root+"deck.html?v="+id;
    public string FileUrl(string id)=>Root+"media/"+id;
    public string InputPath(string id)=>Path.Combine(Work,id+".wav");
    async Task Accept(){try{while(!stop.IsCancellationRequested){var c=await listener.AcceptTcpClientAsync(stop.Token);_=Serve(c);}}catch(OperationCanceledException){}catch(SocketException){}}
    static async Task<string> Line(Stream s,CancellationToken token){var bytes=new List<byte>();var b=new byte[1];while(bytes.Count<8192){if(await s.ReadAsync(b,token)==0)break;if(b[0]==10)break;if(b[0]!=13)bytes.Add(b[0]);}return Encoding.ASCII.GetString(bytes.ToArray());}
    async Task Serve(TcpClient client)
    {
        using(client)using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
        try
        {
            timeout.CancelAfter(TimeSpan.FromMinutes(10));var s=client.GetStream();var request=(await Line(s,timeout.Token)).Split(' ');if(request.Length<2)return;
            var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string line;
            while((line=await Line(s,timeout.Token)).Length>0){int k=line.IndexOf(':');if(k>0)headers[line[..k]]=line[(k+1)..].Trim();if(headers.Count>64)return;}
            if(Program.FileTest)File.AppendAllText(Path.Combine(Program.TestPath,"local-requests.txt"),request[0]+" "+request[1]+" HOST "+headers.GetValueOrDefault("Host")+"\n");
            string route=request[1].Split('?')[0];if(!route.StartsWith("/"+Token+"/")||headers.GetValueOrDefault("Host")!=new Uri(Origin).Authority){await Reply(s,404,[]);return;}
            route=route[(Token.Length+2)..];
            if(request[0]=="POST"&&route.StartsWith("input/")&&headers.GetValueOrDefault("Origin")==Origin)
            {
                string id=route[6..];if(!files.ContainsKey(id)||!long.TryParse(headers.GetValueOrDefault("Content-Length"),out long size)||size<44||size>700_000_000){await Reply(s,400,[]);return;}
                string path=InputPath(id);await using(var file=new FileStream(path+".partial",FileMode.Create,FileAccess.Write))
                {var buffer=new byte[65536];while(size>0){int n=await s.ReadAsync(buffer.AsMemory(0,(int)Math.Min(size,buffer.Length)),timeout.Token);if(n==0)throw new IOException("Prekinut prenos lokalnog audio zapisa.");await file.WriteAsync(buffer.AsMemory(0,n),timeout.Token);size-=n;}}
                File.Move(path+".partial",path,true);await Reply(s,200,Encoding.UTF8.GetBytes("ok"));return;
            }
            if(request[0]!="GET"){await Reply(s,405,[]);return;}
            if(route=="deck.html"){string title="Lokalni audio";var query=new Uri(Origin+request[1]).Query;string id=query.StartsWith("?v=")?query[3..]:"";if(files.TryGetValue(id,out var file))title=Path.GetFileName(file);string html=Program.Resource("local-deck.html").Replace("__TITLE__",WebUtility.HtmlEncode(title));await Reply(s,200,Encoding.UTF8.GetBytes(html),"text/html; charset=utf-8");return;}
            if(route is "vendor/soundtouch-api.js" or "vendor/soundtouch-processor.js"){await Reply(s,200,Encoding.UTF8.GetBytes(Program.Resource(route.Replace('/','.'))),"application/javascript");return;}
            if(route is "local-remix.js" or "local-audio.js" or "scratch-worklet.js" or "analysis.js"){await Reply(s,200,Encoding.UTF8.GetBytes(Program.Resource(route)),"application/javascript");return;}
            if(!route.StartsWith("media/")||!files.TryGetValue(route[6..],out var path2)){await Reply(s,404,[]);return;}
            await using var input=new FileStream(path2,FileMode.Open,FileAccess.Read,FileShare.Read);long start=0,end=input.Length-1;bool partial=false;
            if(headers.TryGetValue("Range",out var range)&&range.StartsWith("bytes=")){var rr=range[6..].Split('-');if(long.TryParse(rr[0],out var n)&&n>=0&&n<input.Length){start=n;partial=true;}if(rr.Length>1&&long.TryParse(rr[1],out long e))end=Math.Min(end,e);if(end<start){await Reply(s,416,[]);return;}}
            string type=Path.GetExtension(path2).ToLowerInvariant() switch{".wav"=>"audio/wav",".mp3"=>"audio/mpeg",".flac"=>"audio/flac",".ogg" or ".opus"=>"audio/ogg",".m4a" or ".mp4"=>"audio/mp4",".aac"=>"audio/aac",".webm"=>"audio/webm",_=>"application/octet-stream"};
            string head=$"HTTP/1.1 {(partial?"206 Partial Content":"200 OK")}\r\nContent-Type: {type}\r\nContent-Length: {end-start+1}\r\nAccept-Ranges: bytes\r\nCache-Control: no-store\r\nConnection: close\r\n"+(partial?$"Content-Range: bytes {start}-{end}/{input.Length}\r\n":"")+"\r\n";
            await s.WriteAsync(Encoding.ASCII.GetBytes(head),timeout.Token);input.Position=start;var chunk=new byte[65536];long remaining=end-start+1;while(remaining>0){int n=await input.ReadAsync(chunk.AsMemory(0,(int)Math.Min(remaining,chunk.Length)),timeout.Token);if(n==0)break;await s.WriteAsync(chunk.AsMemory(0,n),timeout.Token);remaining-=n;}
        }
        catch(Exception e){if(Program.FileTest)try{File.AppendAllText(Path.Combine(Program.TestPath,"local-server-error.txt"),e.ToString()+"\n");}catch{}}
    }
    static async Task Reply(Stream stream,int status,byte[] bytes,string type="text/plain"){await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} OK\r\nContent-Type: {type}\r\nContent-Length: {bytes.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n"));await stream.WriteAsync(bytes);}
    public void Dispose(){stop.Cancel();listener.Stop();}
}

