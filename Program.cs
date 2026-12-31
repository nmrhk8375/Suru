using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Windows.Forms;
using XtraForm = DevExpress.XtraEditors.XtraForm;
using Npgsql;

namespace Suru
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("tr-TR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            while (true)
            {
                var farm = new Farm();
                using (var login = new LoginWindow(farm))
                    if (login.ShowDialog()!=DialogResult.OK) return;
                using (var main = new MainWindow(farm))
                {
                    Application.Run(main);
                    if (!main.LogOut) return;
                }
            }
        }
    }

    internal class Window : XtraForm
    {
        protected static readonly Color Pine = Color.FromArgb(19,61,52), Green = Color.FromArgb(28,121,88),
            Ink = Color.FromArgb(27,50,44), Muted = Color.FromArgb(84,107,100), Paper = Color.FromArgb(244,247,244);
        private static readonly Icon AppIcon = new Icon(typeof(Window).Assembly.GetManifestResourceStream("Suru.ico"), 32, 32);
        private static readonly Bitmap Brand = new Bitmap(typeof(Window).Assembly.GetManifestResourceStream("Suru256.png"));

        protected static void AddLogo(Control parent, int x, int y, int size)
        {
            parent.Controls.Add(new PictureBox { Image=Brand, Bounds=new Rectangle(x,y,size,size),
                SizeMode=PictureBoxSizeMode.Zoom, TabStop=false });
        }

        protected Window()
        {
            Icon=AppIcon;
            StartPosition=FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI",10);
            BackColor=Paper;
            ForeColor=Ink;
            AutoScaleMode=AutoScaleMode.Dpi;
        }
        protected static Label TextAt(Control parent,string text,int x,int y,int width,int height,float size=10,bool bold=false,Color? color=null)
        {
            var l=new Label {Text=text,Bounds=new Rectangle(x,y,width,height),TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=color??Ink,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true,UseMnemonic=false};
            parent.Controls.Add(l);
            return l;
        }
        protected static Button ActionAt(Control parent,string title,int x,int y,int w,EventHandler click,bool primary=false)
        {
            var b=new Button {Text=title,Bounds=new Rectangle(x,y,w,38),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
                BackColor=primary?Green:Color.White,ForeColor=primary?Color.White:Pine};
            b.FlatAppearance.BorderSize=0;
            b.Click+=click;
            parent.Controls.Add(b);
            return b;
        }
        protected void Warn(string message) => MessageBox.Show(this,message,"Sürü",MessageBoxButtons.OK,MessageBoxIcon.Information);
        protected async Task<bool> RunWork(Action work)
        {
            Enabled=false;
            UseWaitCursor=true;
            try { await Task.Run(work); return true; }
            catch(PostgresException ex)
            {
                Warn(ex.SqlState=="23505"?"Bu e-posta, küpe veya günlük süt kaydı zaten var.":
                    ex.SqlState=="23503"?"Bağlantılı kayıtları kontrol edin. Geçmişi olan hayvan silinemez.":
                    ex.SqlState=="42P01"?"Veritabanında schema.sql dosyasını çalıştırın.":"Veritabanı işlemi tamamlanamadı ("+ex.SqlState+").");
            }
            catch(InvalidOperationException ex) { Warn(ex.Message); }
            catch(Exception) { Warn("Bağlantı kurulamadı. PostgreSQL hizmetini ve SURU_DB ayarını kontrol edin."); }
            finally { if (!IsDisposed) { Enabled=true; UseWaitCursor=false; } }
            return false;
        }
    }

    internal sealed class LoginWindow : Window
    {
        public LoginWindow(Farm farm)
        {
            Text="Sürü  ·  Hesap";
            ClientSize=new Size(700,410);
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false;
            var left=new Panel{Dock=DockStyle.Left,Width=275,BackColor=Pine};
            Controls.Add(left);
            AddLogo(left,27,49,55);
            TextAt(left,"Sürü",90,43,170,66,32,true,Color.White);
            TextAt(left,"Çiftlik yönetimi",32,108,210,32,13,false,Color.Honeydew);
            TextAt(left,"Hayvanlar, üretim ve finans\r\ntek ekranda.",32,290,230,70,11,false,Color.Honeydew);
            TextAt(this,"Hoş geldiniz",315,38,340,49,21,true);
            TextAt(this,"E-posta",315,106,335,24);
            var email=new TextBox{Bounds=new Rectangle(315,134,335,30),MaxLength=254};
            TextAt(this,"Parola  ·  En az 8 karakter",315,181,335,24);
            var pass=new TextBox{Bounds=new Rectangle(315,210,335,30),UseSystemPasswordChar=true,MaxLength=256};
            Controls.AddRange(new Control[]{email,pass});
            async void Authenticate(object sender,EventArgs args)
            {
                var address=email.Text.Trim().ToLowerInvariant();
                var password=pass.Text;
                try { if (new MailAddress(address).Address!=address) throw new FormatException(); }
                catch(Exception) { Warn("Geçerli bir e-posta adresi girin."); return; }
                if(password.Length<8) { Warn("En az 8 karakterli bir parola girin."); return; }
                bool ok=false,register=((Button)sender).Tag!=null;
                if (!await RunWork(()=>ok=farm.Login(address,password,register))) return;
                if(ok) DialogResult=DialogResult.OK;
                else Warn("E-posta veya parola hatalı.");
            }
            AcceptButton=ActionAt(this,"Giriş yap",315,266,335,Authenticate,true);
            ActionAt(this,"Hesap oluştur",315,318,335,Authenticate).Tag=true;
        }
    }

    internal sealed class Editor : Window
    {
        public readonly Dictionary<string,object> Values=new Dictionary<string,object>();
        private readonly Dictionary<Field,Control> editors=new Dictionary<Field,Control>();
        public Editor(Farm farm,Module module,DataRow row)
        {
            Text=module.Title;
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false;
            StartPosition=FormStartPosition.CenterParent;
            int bottom=92+((module.Fields.Length+1)/2)*72;
            ClientSize=new Size(646,bottom+78);
            TextAt(this,module.Title+"  /  "+(row==null?"Yeni kayıt":"Düzenle"),25,18,594,49,18,true);
            int index=0;
            foreach(var f in module.Fields)
            {
                int x=26+index%2*305,y=82+index/2*72;
                index++;
                var value=row==null?null:row[f.Key];
                TextAt(this,f.Caption,x,y,280,23);
                Control control;
                if(f.Type=="animal"||f.Choices.Length>1)
                {
                    var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
                    if(f.Type=="animal")
                    {
                        combo.DisplayMember="Label";
                        combo.ValueMember="Id";
                        combo.DataSource=farm.Rows(0).Select(a=>new {Id=(int)a["id"],Label=farm.Animal(a["id"])}).ToList();
                        if(value!=null) combo.SelectedValue=value;
                        else combo.SelectedIndex=-1;
                    }
                    else { combo.Items.AddRange(f.Choices); combo.SelectedItem=value??f.Choices[0]; }
                    control=combo;
                }
                else if(f.Type=="date"||f.Type=="due")
                {
                    var date=new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=f.Type=="due"};
                    if(f.Type=="date") date.MaxDate=DateTime.Today;
                    date.Value=value is DateTime?(DateTime)value:DateTime.Today;
                    date.Checked=value is DateTime||f.Type=="date";
                    control=date;
                }
                else if(f.Type=="bool") control=new CheckBox{Checked=value is bool&&(bool)value,Text="Tamamlandı"};
                else if(f.Type=="temp"||f.Type=="number"||f.Type=="positive")
                    control=new NumericUpDown{DecimalPlaces=2,Minimum=f.Type=="temp"?-100:0,Maximum=9999999,Value=value==null?0:(decimal)value};
                else control=new TextBox{Text=Convert.ToString(value),MaxLength=250};
                control.Bounds=new Rectangle(x,y+27,280,28);
                Controls.Add(control);
                editors.Add(f,control);
            }
            var summary=TextAt(this,"",26,bottom,315,38,11,true,Green);
            void Calculate(object sender,EventArgs args)
            {
                var numbers=editors.Values.OfType<NumericUpDown>().ToArray();
                if(module.Table=="finance") summary.Text="Toplam   "+(numbers[0].Value*numbers[1].Value).ToString("N2")+" ₺";
                if(module.Table=="milk") summary.Text="Toplam   "+numbers.Take(3).Sum(n=>n.Value).ToString("N2")+" L";
            }
            foreach(var n in editors.Values.OfType<NumericUpDown>()) n.ValueChanged+=Calculate;
            Calculate(null,null);
            CancelButton=ActionAt(this,"İptal",358,bottom,108,(s,e)=>DialogResult=DialogResult.Cancel);
            AcceptButton=ActionAt(this,"Kaydet",479,bottom,132,(s,e)=>Submit(module),true);
        }
        private void Submit(Module module)
        {
            foreach(var pair in editors)
            {
                Field f=pair.Key;
                Control c=pair.Value;
                object v=c.Text.Trim();
                if(c is ComboBox box) v=f.Type=="animal"?box.SelectedValue:box.SelectedItem;
                if(c is CheckBox check) v=check.Checked;
                if(c is DateTimePicker d) v=d.Checked?(object)d.Value.Date:DBNull.Value;
                if(c is NumericUpDown number) v=number.Value;
                if(v==null||(f.Type=="required"&&string.IsNullOrWhiteSpace((string)v))||(f.Type=="positive"&&(decimal)v<=0))
                { Warn(f.Caption+" için geçerli bir değer girin."); c.Focus(); return; }
                Values[f.Key]=v;
            }
            if(module.Table=="milk"&&(decimal)Values["morning"]+(decimal)Values["noon"]+(decimal)Values["evening"]<=0)
            { Warn("Süt toplamı sıfırdan büyük olmalı."); return; }
            if(module.Table=="health"&&Values["due"] is DateTime due&&due<(DateTime)Values["day"])
            { Warn("Kontrol tarihi işlemden önce olamaz."); return; }
            DialogResult=DialogResult.OK;
        }
    }
}
