using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Suru
{
    internal sealed class MainWindow : Window
    {
        readonly Farm farm;
        readonly Panel body=new Panel {Dock=DockStyle.Fill,AutoScroll=true};
        readonly string[] titles={"Genel bakış","Hayvanlar","Süt üretimi","Sağlık","Finans","Raporlar"};
        readonly Button[] nav=new Button[6];
        int page;
        public bool LogOut {get;private set;}
        public MainWindow(Farm data)
        {
            farm=data;
            Text="Sürü   /   Çiftlik yönetimi";
            MinimumSize=new Size(990,650);
            ClientSize=new Size(1250,775);
            var side=new Panel {Width=202,Dock=DockStyle.Left,BackColor=Pine};
            Controls.Add(body);
            Controls.Add(side);
            AddLogo(side,18,29,42);
            TextAt(side,"Sürü",64,26,128,46,24,true,Color.White);
            TextAt(side,"ÇİFTLİK YÖNETİMİ",27,74,170,21,9,false,Color.Honeydew);

            for(int i=0;i<nav.Length;i++)
            {
                int p=i;
                nav[i]=ActionAt(side,"   "+titles[i],12,138+i*49,178,(s,e)=>ShowPage(p));
                var symbol=Symbols.Draw(i,Color.White,19);
                nav[i].Image=symbol;
                nav[i].Disposed+=(s,e)=>symbol.Dispose();
                nav[i].ImageAlign=ContentAlignment.MiddleLeft;
                nav[i].TextImageRelation=TextImageRelation.ImageBeforeText;
                nav[i].Padding=new Padding(9,0,0,0);
                nav[i].TextAlign=ContentAlignment.MiddleLeft;
                nav[i].ForeColor=Color.White;
            }
            var user=TextAt(side,farm.Email,19,side.Height-106,168,32,9,false,Color.White);
            user.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
            var exit=ActionAt(side,"Çıkış yap",15,side.Height-64,170,(s,e)=>{LogOut=true;Close();},true);
            exit.Anchor=user.Anchor;
            Shown+=async(s,e)=>await RefreshData();
            body.Resize+=(s,e)=>{if(body.IsHandleCreated && body.Controls.Count>0) LayoutContent();};
        }
        async Task RefreshData()
        {
            await RunWork(farm.Load);
            if(!IsDisposed) ShowPage(page);
        }
        void LayoutContent()
        {
            foreach(Control c in body.Controls)
                if(c.Tag is Action<Control> place) place(c);
        }
        void Place(Control c,Action<Control> position)
        {
            c.Tag=position;
            position(c);
        }
        int W=>Math.Max(754,body.ClientSize.Width);
        void ShowPage(int p)
        {
            page=p;
            body.SuspendLayout();
            while(body.Controls.Count>0) body.Controls[0].Dispose();
            body.AutoScrollPosition=Point.Empty;
            for(int i=0;i<nav.Length;i++) nav[i].BackColor=p==i?Green:Pine;
            TextAt(body,titles[p],26,20,340,43,21,true);
            TextAt(body,DateTime.Today.ToString("dd MMMM yyyy, dddd"),28,64,350,24,10,false,Muted);
            Place(ActionAt(body,"Yenile",0,32,96,async(s,e)=>await RefreshData()),c=>c.Left=W-281);
            if(p==0)
            {
                var menu=new ContextMenuStrip();
                for(int i=0;i<4;i++){
                    int index=i;
                    menu.Items.Add(titles[i+1],null,async(s,e)=>await Edit(index,null));
                }
                var add=ActionAt(body,"＋  Yeni kayıt",0,32,146,(s,e)=>menu.Show((Control)s,0,38),true);
                add.Disposed+=(s,e)=>menu.Dispose();
                Place(add,c=>c.Left=W-174);
                Dashboard();
            }
            else if(p==5) Reports();
            else ListRecords(p-1);
            body.ResumeLayout(true);
        }

        Panel Block(int y,int h,int column,int count)
        {
            var box=new Panel{Top=y,Height=h,BackColor=Color.White};
            body.Controls.Add(box);
            Place(box,c=>{int unit=(W-42)/count;c.Left=28+unit*column;c.Width=unit-14;});
            return box;
        }
        void IconAt(Control parent,int kind,int x,int y,int size,Color color)
        {
            var image=Symbols.Draw(kind,color,size);
            var icon=new PictureBox{Bounds=new Rectangle(x,y,size,size),Image=image};
            icon.Disposed+=(s,e)=>image.Dispose();
            parent.Controls.Add(icon);
        }
        void Dashboard()
        {
            var today=DateTime.Today;
            var net=farm.Money(today,"Gelir")-farm.Money(today,"Gider");
            string[] labels={"Toplam hayvan","Bugünkü süt","Kontrol bekleyen","Aylık net"};
            string[] values={farm.Rows(0).Count().ToString(),farm.Milk(today).ToString("N1")+" L",farm.Upcoming.Count().ToString(),net.ToString("N0")+" ₺"};
            for(int i=0;i<4;i++)
            {
                int p=i+1;
                var box=Block(111,120,i,4);
                IconAt(box,p,16,13,22,i==2?Color.Sienna:Green);
                TextAt(box,labels[i],16,40,box.Width-20,26,10,false,Muted);
                var v=TextAt(box,values[i],16,65,box.Width-18,46,17,true,i==2?Color.Sienna:Green);
                v.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
                box.Cursor=Cursors.Hand;
                box.Click+=(s,e)=>ShowPage(p);
                foreach(Control child in box.Controls) child.Click+=(s,e)=>ShowPage(p);
            }
            var graph=Block(248,260,0,1);
            TextAt(graph,"Süt üretimi   /   Son 7 gün (L)",18,10,380,36,13,true);
            graph.Resize+=(s,e)=>graph.Invalidate();
            graph.Paint+=(s,e)=>{
                var g=e.Graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var data=Enumerable.Range(-6,7).Select(i=>farm.Milk(today.AddDays(i))).ToArray();
                float high=(float)Math.Max(1,data.Max());
                using(var brush=new SolidBrush(Green))
                using(var pale=new SolidBrush(Color.FromArgb(153,211,183)))
                {
                    for(int i=0;i<7;i++)
                    {
                        int x=graph.Width*(2*i+1)/14;
                        float h=(float)data[i]/high*126;
                        g.FillRectangle(i==6?brush:pale,x-24,213-h,48,h);
                        g.DrawString(data[i].ToString("0.##"),Font,brush,x-19,189-h);
                        g.DrawString(today.AddDays(i-6).ToString("ddd"),Font,Brushes.DimGray,x-16,221);
                    }
                }
            };
            var due=Block(526,Math.Max(134,78+farm.Upcoming.Count()*38),0,1);
            TextAt(due,"Kontrol takvimi   /   Gecikenler ve gelecek 7 gün",18,12,610,35,12,true);
            int y=56;
            if(!farm.Upcoming.Any()) TextAt(due,"Bekleyen kontrol yok.",18,y,440,30);
            foreach(var r in farm.Upcoming)
            {
                DateTime day=(DateTime)r["due"];
                TextAt(due,day.ToString("dd MMM yyyy"),18,y,125,30,10,true,day<today?Color.Firebrick:Green);
                TextAt(due,farm.Animal(r["animal"]),155,y,215,30);
                TextAt(due,(string)r["treatment"],380,y,165,30);
                ActionAt(due,"İncele",548,y,92,async(s,e)=>await Edit(2,r));
                y+=38;
            }
        }

        DataGridView Grid(Control parent)
        {
            var grid=new DataGridView{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.AllCells,MultiSelect=false,RowHeadersVisible=false,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
                CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Paper,EnableHeadersVisualStyles=false};
            grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(224,238,230);
            grid.ColumnHeadersDefaultCellStyle.ForeColor=Pine;
            grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(8);
            grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(202,234,218);
            grid.DefaultCellStyle.SelectionForeColor=Pine;
            grid.DefaultCellStyle.Padding=new Padding(8,0,8,0);
            grid.RowTemplate.Height=42;
            parent.Controls.Add(grid);
            return grid;
        }
        void Fill(DataGridView grid,int index,string query="",int animal=0)
        {
            var module=farm.Modules[index];
            grid.Rows.Clear();
            grid.Columns.Clear();
            foreach(var f in module.Fields) grid.Columns.Add(f.Key,f.Caption);
            if(index==1||index==3) grid.Columns.Add("total",index==1?"Toplam (L)":"Toplam (₺)");
            foreach(DataGridViewColumn col in grid.Columns) col.SortMode=DataGridViewColumnSortMode.NotSortable;
            foreach(var row in farm.Rows(index))
            {
                if(animal!=0&&(int)row["animal"]!=animal) continue;
                var cells=grid.Columns.Cast<DataGridViewColumn>().Select(c=>{
                    object value=row[c.Name];
                    if(c.Name=="animal") return farm.Animal(value);
                    if(value is DateTime date) return date.ToString("dd.MM.yyyy");
                    if(value is bool done) return done?"Evet":"Hayır";
                    if(value is decimal amount) return amount.ToString("N2");
                    return Convert.ToString(value);
                }).ToArray();
                if(cells.Any(s=>s.ToLower().Contains(query.Trim().ToLower())))
                    grid.Rows[grid.Rows.Add(cells)].Tag=row;
            }
        }
        void ListRecords(int index)
        {
            Place(ActionAt(body,"＋  Yeni kayıt",0,32,146,async(s,e)=>await Edit(index,null),true),c=>c.Left=W-174);
            TextAt(body,"Ara",28,111,42,31);
            var search=new TextBox{Bounds=new Rectangle(72,114,223,30)};
            body.Controls.Add(search);
            var grid=Grid(body);
            Place(grid,c=>c.Bounds=new Rectangle(28,168,W-56,Math.Max(304,body.ClientSize.Height-210)));
            DataRow Selected()=>grid.CurrentRow?.Tag as DataRow;
            void UpdateList()
            {
                Fill(grid,index,search.Text);
                grid.AccessibleName=grid.Rows.Count+" kayıt";
            }
            search.TextChanged+=(s,e)=>UpdateList();
            UpdateList();
            async void EditSelected(object s,EventArgs e)
            {
                if(Selected()!=null) await Edit(index,Selected()); else Warn("Önce bir kayıt seçin.");
            }
            grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0) EditSelected(s,e);};
            if(index==0) ActionAt(body,"Hayvan kartı",313,106,136,(s,e)=>{if(Selected()!=null) Profile(Selected());else Warn("Önce bir hayvan seçin.");});
            ActionAt(body,"Düzenle",458,106,110,EditSelected);
            ActionAt(body,"Sil",578,106,83,async(s,e)=>{
                var r=Selected();
                if(r==null){Warn("Önce bir kayıt seçin.");return;}
                if(MessageBox.Show(this,"Seçili kayıt kalıcı olarak silinsin mi?","Sürü",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                if(await RunWork(()=>farm.Save(farm.Modules[index],(int)r["id"],null))) await RefreshData();
            }).ForeColor=Color.Firebrick;
        }
        void Profile(DataRow animal)
        {
            using(var dialog=new Form{Icon=this.Icon,Text="Hayvan kartı",Font=Font,ClientSize=new Size(903,510),StartPosition=FormStartPosition.CenterParent})
            {
                TextAt(dialog,farm.Animal(animal["id"]),20,8,800,48,19,true);
                TextAt(dialog,animal["breed"]+"   /   "+animal["barn"]+"   /   "+animal["status"]+"   /   "+animal["kg"]+" kg",22,57,837,32);
                var tabs=new TabControl{Bounds=new Rectangle(20,104,863,380),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom};
                dialog.Controls.Add(tabs);
                for(int i=1;i<=2;i++){
                    var tab=new TabPage(titles[i+1]);
                    tabs.TabPages.Add(tab);
                    var grid=Grid(tab);
                    grid.Dock=DockStyle.Fill;
                    Fill(grid,i,"",(int)animal["id"]);
                }
                dialog.ShowDialog(this);
            }
        }
        async Task Edit(int index,DataRow row)
        {
            if((index==1||index==2)&&!farm.Rows(0).Any()){Warn("Önce bir hayvan ekleyin.");return;}
            var module=farm.Modules[index];
            using(var editor=new Editor(farm,module,row))
            {
                while(editor.ShowDialog(this)==DialogResult.OK)
                {
                    if(await RunWork(()=>farm.Save(module,row==null?0:(int)row["id"],editor.Values)))
                    { await RefreshData();return; }
                    editor.DialogResult=DialogResult.None;
                }
            }
        }
        void Reports()
        {
            var grid=Grid(body);
            Place(grid,c=>c.Bounds=new Rectangle(28,112,W-56,Math.Max(390,body.ClientSize.Height-156)));
            foreach(string t in new[]{"Dönem","Süt (L)","Gelir (₺)","Gider (₺)","Net (₺)"}) grid.Columns.Add(t,t);
            foreach(DataGridViewColumn col in grid.Columns) col.SortMode=DataGridViewColumnSortMode.NotSortable;
            for(int i=0;i<12;i++)
            {
                var month=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1).AddMonths(-i);
                var income=farm.Money(month,"Gelir");
                var expense=farm.Money(month,"Gider");
                var milk=farm.Rows(1).Where(r=>(DateTime)r["day"]>=month&&(DateTime)r["day"]<month.AddMonths(1)).Sum(r=>(decimal)r["total"]);
                grid.Rows.Add(month.ToString("MMMM yyyy"),milk.ToString("N2"),income.ToString("N2"),expense.ToString("N2"),(income-expense).ToString("N2"));
            }
            Place(ActionAt(body,"Yazdır / PDF",0,32,146,(s,e)=>{
                using(var doc=new PrintDocument{DocumentName="Sürü - Yıllık rapor"})
                using(var print=new PrintDialog{Document=doc,UseEXDialog=true})
                {
                    doc.DefaultPageSettings.Landscape=true;
                    doc.PrintPage+=(sender,args)=>{
                        using(var font=new Font("Segoe UI",10))
                        {
                            var area=args.MarginBounds;
                            args.Graphics.DrawString("Sürü   /   Son 12 ay   /   "+DateTime.Today.ToShortDateString(),font,Brushes.Black,area.Left,area.Top);
                            for(int i=0;i<5;i++)
                            {
                                int x=area.Left+area.Width*i/5;
                                args.Graphics.DrawString(grid.Columns[i].HeaderText,font,Brushes.DarkGreen,x,area.Top+55);
                                foreach(DataGridViewRow row in grid.Rows)
                                    args.Graphics.DrawString((string)row.Cells[i].Value,font,Brushes.Black,x,area.Top+90+row.Index*29);
                            }
                        }
                    };
                    try { if(print.ShowDialog(this)==DialogResult.OK) doc.Print(); }
                    catch(Exception){Warn("Yazıcı ayarlarını kontrol edin.");}
                }
            },true),c=>c.Left=W-174);
        }
    }
}
