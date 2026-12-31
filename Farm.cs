using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Npgsql;

namespace Suru
{
    // Each fixed field definition maps a PostgreSQL column to its editor.
    internal sealed class Field
    {
        public readonly string Key, Caption, Type;
        public readonly string[] Choices;
        public Field(string definition)
        {
            var parts = definition.Split(':');
            Key = parts[0];
            Caption = parts[1];
            Type = parts.Length > 2 ? parts[2] : "text";
            Choices = Type.Split('|');
        }
    }

    internal sealed class Module
    {
        public readonly string Table, Title;
        public readonly Field[] Fields;
        public DataTable Rows = new DataTable();
        public Module(string table, string title, params string[] fields)
        {
            Table = table;
            Title = title;
            Fields = fields.Select(s => new Field(s)).ToArray();
        }
    }

    internal sealed class Farm
    {
        public readonly Module[] Modules = {
            new Module("animals","Hayvanlar","tag:Küpe no:required","name:İsim:required","breed:Irk:required",
                "sex:Cinsiyet:Dişi|Erkek","born:Doğum tarihi:date","kg:Ağırlık (kg):positive","barn:Ahır / bölüm","status:Durum:Sağlıklı|Hasta|Takipte"),
            new Module("milk","Süt üretimi","animal:Hayvan:animal","day:Tarih:date","morning:Sabah (L):number",
                "noon:Öğle (L):number","evening:Akşam (L):number","quality:Kalite:A|B|C","temperature:Sıcaklık (°C):temp","notes:Notlar"),
            new Module("health","Sağlık","animal:Hayvan:animal","day:Tarih:date","kind:İşlem:Kontrol|Aşı|Tedavi",
                "treatment:Uygulama / aşı adı:required","dose:Doz / miktar","temperature:Vücut sıcaklığı (°C):temp",
                "notes:Belirtiler ve notlar","due:Sonraki kontrol:due","done:Kontrol tamamlandı:bool"),
            new Module("finance","Finans","day:Tarih:date","kind:Tür:Gelir|Gider","category:Kategori:required",
                "amount:Miktar:positive","price:Birim fiyat (₺):positive","customer:Müşteri / firma","payment:Ödeme:Nakit|Kredi kartı|Çek|Havale")
        };

        private int owner;
        public string Email { get; private set; }
        private static NpgsqlConnection Open()
        {
            var c = new NpgsqlConnection(Environment.GetEnvironmentVariable("SURU_DB") ??
                ConfigurationManager.ConnectionStrings["PostgreSQLConnection"].ConnectionString);
            try { c.Open(); return c; }
            catch { c.Dispose(); throw; }
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password,salt,600000,HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        public bool Login(string email, string password, bool register)
        {
            using (var c = Open())
            {
                if (register)
                {
                    var salt = new byte[16];
                    using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
                    using (var insert = new NpgsqlCommand("INSERT INTO suru.accounts(email,salt,digest) VALUES(@email,@salt,@digest) RETURNING id",c))
                    {
                        insert.Parameters.AddWithValue("email",email);
                        insert.Parameters.AddWithValue("salt",salt);
                        insert.Parameters.AddWithValue("digest",Derive(password,salt));
                        owner = (int)insert.ExecuteScalar();
                    }
                }
                else using (var cmd = new NpgsqlCommand("SELECT id,salt,digest FROM suru.accounts WHERE email=@email",c))
                {
                    cmd.Parameters.AddWithValue("email",email);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return false;
                        byte[] hash = Derive(password,(byte[])r[1]), expected = (byte[])r[2];
                        if (hash.Length != expected.Length) return false;
                        int difference = 0;
                        for (int i=0;i<hash.Length;i++) difference |= hash[i] ^ expected[i];
                        if (difference != 0) return false;
                        owner = r.GetInt32(0);
                    }
                }
                Email = email;
                return true;
            }
        }

        public void Load()
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.RepeatableRead))
            {
                var tables = new List<DataTable>();
                foreach (var m in Modules)
                {
                    string extra = m.Table=="milk" ? ", morning+noon+evening AS total" :
                        m.Table=="finance" ? ", round(amount*price,2) AS total" : "";
                    using (var cmd = new NpgsqlCommand("SELECT *"+extra+" FROM suru."+m.Table+
                        " WHERE owner=@owner ORDER BY "+(m.Table=="animals"?"":"day DESC, ")+"id DESC",c,tx))
                    {
                        cmd.Parameters.AddWithValue("owner",owner);
                        var table = new DataTable();
                        using (var reader = cmd.ExecuteReader()) table.Load(reader);
                        tables.Add(table);
                    }
                }
                tx.Commit();
                for (int i=0;i<Modules.Length;i++) Modules[i].Rows=tables[i];
            }
        }

        public void Save(Module m, int id, Dictionary<string,object> values)
        {
            var keys = m.Fields.Select(f=>f.Key);
            string sql = values==null ? "DELETE FROM suru."+m.Table :
                id==0 ? "INSERT INTO suru."+m.Table+" (owner,"+string.Join(",",keys)+") VALUES (@owner,@"+string.Join(",@",keys)+")" :
                "UPDATE suru."+m.Table+" SET "+string.Join(",",keys.Select(k=>k+"=@"+k));
            if (id!=0) sql+=" WHERE id=@id AND owner=@owner";
            using (var c=Open())
            using (var cmd=new NpgsqlCommand(sql,c))
            {
                cmd.Parameters.AddWithValue("owner",owner);
                if (id!=0) cmd.Parameters.AddWithValue("id",id);
                if (values!=null)
                    foreach (var k in keys) cmd.Parameters.AddWithValue(k,values[k]);
                if (cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Kayıt değişti. Listeyi yenileyin.");
            }
        }

        public IEnumerable<DataRow> Rows(int index) => Modules[index].Rows.AsEnumerable();
        public decimal Milk(DateTime date) => Rows(1).Where(r=>(DateTime)r["day"]==date).Sum(r=>(decimal)r["total"]);
        public decimal Money(DateTime month,string kind) => Rows(3).Where(r=> (string)r["kind"]==kind &&
            ((DateTime)r["day"]).Year==month.Year && ((DateTime)r["day"]).Month==month.Month).Sum(r=>(decimal)r["total"]);
        public IEnumerable<DataRow> Upcoming => Rows(2).Where(r=>!r.IsNull("due") && !(bool)r["done"] &&
            (DateTime)r["due"]<=DateTime.Today.AddDays(7)).OrderBy(r=>r["due"]);
        public string Animal(object id)
        {
            var r=Rows(0).First(a=>a["id"].Equals(id));
            return r["name"]+" · "+r["tag"];
        }
    }
}
