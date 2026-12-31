using System;
using System.Collections.Generic;
using System.Linq;
using Suru;

internal static class Smoke
{
    static void Check(bool valid) { if(!valid) throw new Exception("Test başarısız."); }

    static void Main()
    { try { Run(); } catch(Exception e) { for (;e!=null;e=e.InnerException) Console.Error.WriteLine(e.GetType().Name+" "+e.Message); Environment.ExitCode=1; } }
    static void Run()
    {
        if(Environment.GetEnvironmentVariable("SURU_TEST_ONLY")!="1" || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SURU_DB")))
            throw new Exception("Yalnızca geçici test veritabanında çalıştırın.");
        var farm=new Farm();
        var day=DateTime.Today;
        string address=Guid.NewGuid()+"@example.invalid";
        string password=Guid.NewGuid().ToString();
        Check(farm.Login(address,password,true));
        Check(!new Farm().Login(address,"invalid-password",false));
        Check(farm.Login(address,password,false));
        void Add(int index,params object[] data)
        {
            var module=farm.Modules[index];
            var values=module.Fields.Select((field,i)=>new {field.Key,Value=data[i]}).ToDictionary(x=>x.Key,x=>x.Value);
            farm.Save(module,0,values);
            farm.Load();
        }
        Add(0,"TR-1","Çiçek","Holstein","Dişi",day.AddYears(-4),510m,"A","Sağlıklı");
        var id=farm.Rows(0).Single()["id"];
        Add(1,id,day,7m,8m,9m,"A",4m,"");
        Add(2,id,day,"Kontrol","Genel","",38m, "",day.AddDays(2),false);
        Add(2,id,day,"Kontrol","Genel","",38m,"",DBNull.Value,false);
        Add(3,day,"Gelir","Süt",24m,15.50m,"","Nakit");
        Add(3,day,"Gider","Yem",1m,25m,"","Nakit");
        Check(farm.Milk(day)==24 && farm.Upcoming.Count()==1 && farm.Money(day,"Gelir")-farm.Money(day,"Gider")==347);
        var cow=farm.Rows(0).Single();
        var change=farm.Modules[0].Fields.ToDictionary(f=>f.Key,f=>cow[f.Key]);
        change["name"]="Boncuk";
        farm.Save(farm.Modules[0],(int)id,change);
        farm.Load();
        Check(farm.Animal(id).StartsWith("Boncuk"));
        var other=new Farm();
        Check(other.Login(Guid.NewGuid()+"@example.invalid",password,true));
        other.Load();
        Check(!other.Rows(0).Any());
        foreach(int i in new[]{1,2,3,0})
            foreach(var r in farm.Rows(i)) farm.Save(farm.Modules[i],(int)r["id"],null);
        farm.Load();
        Check(farm.Modules.All(m=>m.Rows.Rows.Count==0));
        Console.WriteLine("PASS: login, isolation, CRUD, milk, appointments, finance");
    }
}
