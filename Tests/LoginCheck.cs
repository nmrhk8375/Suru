using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Suru;

// Local test harness only. The Windows application does not compile this file.
internal static class LoginCheck
{
    const string Address="http://127.0.0.1:5187/";
    const string TestEmail="kahraman@suru.test";
    static void Main(string[] args)
    {
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SURU_DB"))) throw new Exception("SURU_DB gerekli.");
        if(args.Length==1 && args[0]=="register")
        {
            var password=Convert.ToBase64String(RandomNumberGenerator.GetBytes(15)).Replace('+','Z').Replace('/','k');
            new Farm().Login(TestEmail,password,true);
            var verified=new Farm();
            if(!verified.Login(TestEmail,password,false)) throw new Exception("Giriş başarısız.");
            verified.Load();
            Console.WriteLine("Doğrulandı: "+verified.Email+" "+password);
            return;
        }
        using var server=new HttpListener();
        server.Prefixes.Add(Address);
        server.Start();
        Console.WriteLine(Address);
        while(true)
        {
            var context=server.GetContext();
            try { Respond(context); }
            catch(Exception){context.Response.StatusCode=500;}
            finally {context.Response.Close();}
        }
    }
    static void Respond(HttpListenerContext context)
    {
        var request=context.Request;
        var response=context.Response;
        if(request.Url.AbsolutePath!="/" || request.UserHostName!="127.0.0.1:5187") { response.StatusCode=404;return; }
        response.ContentType="text/html; charset=utf-8";
        response.Headers["Cache-Control"]="no-store";
        response.Headers["Content-Security-Policy"]="default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
        string message="",result="";
        if(request.HttpMethod=="POST")
        {
            if(request.Headers["Origin"]!=Address.TrimEnd('/') || request.ContentLength64<0 || request.ContentLength64>4096)
            {response.StatusCode=403;return;}
            using var reader=new StreamReader(request.InputStream,Encoding.UTF8);
            var form=HttpUtility.ParseQueryString(reader.ReadToEnd());
            var email=(form["email"]??"").Trim().ToLowerInvariant();
            var farm=new Farm();
            if(email==TestEmail && farm.Login(email,form["password"]??"",false))
            {
                farm.Load();
                result=$"<h1>Giriş başarılı</h1><p>{farm.Email}</p><p>PostgreSQL bağlantısı doğrulandı.</p><p>Hayvan sayısı <b>{farm.Modules[0].Rows.Rows.Count}</b><br>Bugünkü süt <b>{farm.Milk(DateTime.Today)} L</b></p><a href='/'>Giriş ekranına dön</a>";
            }
            else message="<p role='alert'>E-posta veya parola hatalı.</p>";
        }
        if(result=="") result="<h1>Hoş geldiniz</h1><p>PostgreSQL hesap doğrulaması</p>"+message+@"<form method='post' action='/' autocomplete='off'>
<label>E-posta<input type='email' name='email' placeholder='kahraman@suru.test' maxlength='254' required></label>
<label>Parola<input type='password' name='password' maxlength='256' required></label>
<button>Giriş yap</button></form>";
        var html=@"<!doctype html><html lang='tr'><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>Sürü | Giriş testi</title>
<style>*{box-sizing:border-box}body{font:16px system-ui;margin:0;background:#edf4ef;color:#143d32;display:grid;min-height:100vh;place-items:center;padding:18px}main{background:white;width:min(100%,440px);border-radius:18px;overflow:hidden;box-shadow:0 14px 60px #123d3412}header{background:#133d34;color:white;padding:24px 34px;display:flex;align-items:center;justify-content:space-between}strong{font-size:28px}small{color:#b8e9cf}section{padding:34px}h1{font-size:26px;margin:0}p{color:#526b60;margin:8px 0 22px;line-height:1.6}label{display:block;margin:18px 0;font-size:14px}input,button{font:inherit;font-size:16px;display:block;padding:13px;width:100%;border-radius:7px;border:1px solid #c9dad1;margin-top:7px}button{background:#197655;color:white;border:none;cursor:pointer}a{color:#197655}[role=alert]{color:#a13218}</style><main><header><strong>Sürü</strong><small>Yerel giriş testi</small></header><section>"+result+"</section></main></html>";
        var bytes=Encoding.UTF8.GetBytes(html);
        response.ContentLength64=bytes.Length;
        response.OutputStream.Write(bytes);
    }
}
