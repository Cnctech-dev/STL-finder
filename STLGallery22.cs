using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
[assembly:System.Reflection.AssemblyTitle("STL Gallery")]
[assembly:System.Reflection.AssemblyDescription("STL Gallery • CNC TECH LLC Armenia")]
[assembly:System.Reflection.AssemblyCompany("CNC TECH LLC Armenia")]
[assembly:System.Reflection.AssemblyProduct("STL Gallery")]
[assembly:System.Reflection.AssemblyCopyright("© 2026 CNC TECH LLC Armenia")]
[assembly:System.Reflection.AssemblyVersion("2.2.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.2.0.0")]
class Gallery:Form {
ComboBox sortBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=245};
static List<FileInfo> Sorted(IEnumerable<FileInfo> source,int mode){
 Func<FileInfo,long> key=f=>mode<2?f.CreationTimeUtc.Ticks:mode<4?f.LastWriteTimeUtc.Ticks:f.Length;
 return (mode%2==0?source.OrderByDescending(key):source.OrderBy(key)).ThenBy(f=>f.FullName,StringComparer.OrdinalIgnoreCase).ToList();
}
static string MakeShortcut(string folder,string target){
 string path=Path.Combine(folder,"STL Gallery 2.2 - CNC TECH.lnk");
 if(File.Exists(path))throw new IOException("Ярлык уже существует: "+path);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(path);link.TargetPath=target;link.WorkingDirectory=Path.GetDirectoryName(target);
 link.Description="STL Gallery • CNC TECH LLC Armenia";link.IconLocation=target+",0";link.Save();
 if(!File.Exists(path))throw new IOException("Не удалось сохранить ярлык.");
 return path;
}
void Shortcut(){
 try{MessageBox.Show("Ярлык создан: "+MakeShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Application.ExecutablePath));}
 catch(Exception ex){MessageBox.Show(ex.Message);}
}

static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"STLViewCNC"),cache=Path.Combine(home,"thumbs1");
static string Key(string s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","");}
static float[] ReadTri(BinaryReader r,StreamReader t,float[] v){
 if(t==null){
 r.ReadSingle();r.ReadSingle();r.ReadSingle();
 for(int i=0;i<9;i++)v[i]=r.ReadSingle();r.ReadUInt16();
 }else{
 int k=0;while(k<9){var line=t.ReadLine();if(line==null){if(k==0)return null;throw new InvalidDataException();}
 line=line.Trim();if(!line.StartsWith("vertex",StringComparison.OrdinalIgnoreCase))continue;
 var a=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);for(int j=1;j<=3;j++)v[k++]=float.Parse(a[j],CultureInfo.InvariantCulture);}
 }return v;
}
static Bitmap Render(string path,int w){
 float[] z=new float[w*w],v=new float[9];int[] pix=new int[w*w];
 for(int i=0;i<pix.Length;i++){pix[i]=unchecked((int)0xffeef3f7);z[i]=float.NegativeInfinity;}
 double l=double.PositiveInfinity,u=l,b=-l,d=b,scale=1;
 using(var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,262144,FileOptions.SequentialScan)){
 BinaryReader r=new BinaryReader(s);long n=0;if(s.Length>=84){s.Position=80;n=r.ReadUInt32();}
 bool bin=n>0&&84+50*n<=s.Length;
 for(int pass=0;pass<2;pass++){
 s.Position=bin?84:0;StreamReader t=bin?null:new StreamReader(s);long num=0;
 while((!bin||num<n)&&ReadTri(r,t,v)!=null){
 num++;
 for(int j=0;j<9;j+=3){
 double x=v[j],y=v[j+1],a=v[j+2],X=(x+y)*.70710678,Y=(x-y)*.35355339-a*.8660254,Z=(x-y)*.61237244+a*.5;
 if(double.IsNaN(X+Y+Z)||Math.Abs(X)+Math.Abs(Y)+Math.Abs(Z)>1e30)throw new InvalidDataException();
 if(pass==0){l=Math.Min(l,X);b=Math.Max(b,X);u=Math.Min(u,Y);d=Math.Max(d,Y);}
 else{v[j]=(float)((X-(l+b)*.5)*scale+w*.5);v[j+1]=(float)((Y-(u+d)*.5)*scale+w*.5);v[j+2]=(float)(Z*scale);}
 }
 if(pass==0)continue;
 float A=v[3]-v[0],B=v[4]-v[1],C=v[5]-v[2],D=v[6]-v[0],E=v[7]-v[1],F=v[8]-v[2],det=A*E-B*D;
 if(Math.Abs(det)<1e-7)continue;
 double nx=B*F-C*E,ny=C*D-A*F,light=Math.Max(0,(-.36*nx-.6*ny+.71*det)*Math.Sign(det)/Math.Sqrt(nx*nx+ny*ny+det*det));
 int c=(int)(55+170*light),color=unchecked((int)0xff000000)|((c*62/100)<<16)|((c*89/100)<<8)|(c+20);
 int x0=(int)Math.Min(v[0],Math.Min(v[3],v[6])),x1=(int)Math.Max(v[0],Math.Max(v[3],v[6])),y0=(int)Math.Min(v[1],Math.Min(v[4],v[7])),y1=(int)Math.Max(v[1],Math.Max(v[4],v[7]));
 for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
 float dx=x+.5f-v[0],dy=y+.5f-v[1],p=(dx*E-dy*D)/det,q=(dy*A-dx*B)/det;
 if(p<0||q<0||p+q>1)continue;int idx=y*w+x;float depth=v[2]+C*p+F*q;if(depth>z[idx]){z[idx]=depth;pix[idx]=color;}
 }
 }
 if(num==0||Math.Max(b-l,d-u)<=0)throw new InvalidDataException();scale=.91*w/Math.Max(b-l,d-u);
 }}
 Bitmap im=new Bitmap(w,w,PixelFormat.Format32bppArgb);var bits=im.LockBits(new Rectangle(0,0,w,w),ImageLockMode.WriteOnly,im.PixelFormat);Marshal.Copy(pix,0,bits.Scan0,pix.Length);im.UnlockBits(bits);return im;
}
static Bitmap Thumb(FileInfo f){
 string p=Path.Combine(cache,Key(f.FullName+":"+f.LastWriteTimeUtc.Ticks+":"+f.Length)+".png");
 try{using(var im=Image.FromFile(p))return new Bitmap(im);}catch{}
 var bmp=Render(f.FullName,288);try{bmp.Save(p,ImageFormat.Png);}catch{}return bmp;
}
const int size=48;
FlowLayoutPanel grid=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.FromArgb(218,228,235)};
FlowLayoutPanel bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true};
Label status=new Label{Dock=DockStyle.Bottom,Height=32};
TextBox query=new TextBox{Width=145};
List<FileInfo> files=new List<FileInfo>(),view=new List<FileInfo>();
HashSet<string> sel=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
string root="",log;int page,rev,skipped;bool busy;
static bool Plain(FileSystemInfo f){return (f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System))==0;}
static bool Allowed(DirectoryInfo dir){
 return !dir.Name.Equals(binName,StringComparison.OrdinalIgnoreCase)&&(dir.Attributes&FileAttributes.ReparsePoint)==0&&(dir.Parent==null||(!dir.Name.Equals("$Recycle.Bin",StringComparison.OrdinalIgnoreCase)&&!dir.Name.Equals("System Volume Information",StringComparison.OrdinalIgnoreCase)&&!dir.Name.Equals("Windows",StringComparison.OrdinalIgnoreCase)&&!dir.Name.Equals("Program Files",StringComparison.OrdinalIgnoreCase)&&!dir.Name.Equals("Program Files (x86)",StringComparison.OrdinalIgnoreCase)&&!dir.Name.Equals("ProgramData",StringComparison.OrdinalIgnoreCase)));
}
void Scan(DirectoryInfo dir){
 try{
 if(!Allowed(dir))return;
 foreach(var f in dir.GetFiles("*.stl"))try{if(f.Extension.Equals(".stl",StringComparison.OrdinalIgnoreCase)&&Plain(f)&&f.Length>=0)files.Add(f);}catch{skipped++;}
 foreach(var sub in dir.GetDirectories())Scan(sub);
 }catch{skipped++;}
}
static void NoLinks(string path){
 for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Папка-ссылка");
}
static bool Same(string a,string b){
 var f=new FileInfo(a);var g=new FileInfo(b);
 if(!Plain(g)||f.Length!=g.Length)return false;
 using(var h=SHA256.Create())using(var x=File.OpenRead(a))using(var y=File.OpenRead(b))return h.ComputeHash(x).SequenceEqual(h.ComputeHash(y));
}
class Entry{public FileInfo file;public string dest;public bool exists;}
static List<Entry> Monthly(IEnumerable<FileInfo> source,string archive,bool stamp){
 NoLinks(archive);var plan=new List<Entry>();var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var f in source.OrderBy(x=>x.FullName,StringComparer.OrdinalIgnoreCase)){
 if(f.FullName.StartsWith(archive+"\\",StringComparison.OrdinalIgnoreCase))continue;
 var dir=Path.Combine(archive,Stamp(f).Substring(0,7));NoLinks(dir);
 var name=stamp?Stamp(f):Path.GetFileNameWithoutExtension(f.Name);
 for(int n=1;;n++){
 string dest=Path.Combine(dir,name+(n==1?"":"_"+n.ToString("D3"))+f.Extension);
 if(used.Contains(dest)||Directory.Exists(dest))continue;
 bool exists=File.Exists(dest);
 if(exists&&!Same(f.FullName,dest))continue;
 used.Add(dest);plan.Add(new Entry{file=f,dest=dest,exists=exists});break;
 }
 }return plan;
}
static void StoreEntry(Entry e,bool move){
 var f=new FileInfo(e.file.FullName);
 if(!f.Exists||!Plain(f)||f.LastWriteTimeUtc!=e.file.LastWriteTimeUtc||f.Length!=e.file.Length||f.CreationTimeUtc!=e.file.CreationTimeUtc)throw new IOException("Исходный файл изменился");
 string dir=Path.GetDirectoryName(e.dest);NoLinks(dir);NoLinks(f.DirectoryName);Directory.CreateDirectory(dir);NoLinks(dir);
 if(move)File.Move(f.FullName,e.dest);
 else{
 string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".partial");
 File.Copy(f.FullName,tmp,false);
 try{File.SetCreationTimeUtc(tmp,f.CreationTimeUtc);File.Move(tmp,e.dest);}
 finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 try{var g=new FileInfo(e.dest);File.Copy(Path.Combine(cache,Key(f.FullName+":"+e.file.LastWriteTimeUtc.Ticks+":"+e.file.Length)+".png"),Path.Combine(cache,Key(g.FullName+":"+g.LastWriteTimeUtc.Ticks+":"+g.Length)+".png"),false);}catch{}
}
async void Collect(){
 if(busy||files.Count==0){MessageBox.Show("Сначала откройте диск или папку с STL.");return;}
 string archive=Path.Combine(root,"STL_Archive");
 if(new DirectoryInfo(root).Name.Equals("STL_Archive",StringComparison.OrdinalIgnoreCase)){MessageBox.Show("Откройте исходный диск или папку над архивом.");return;}
 bool move=false,stamp=false;
 using(var dlg=new Form{Text="Сбор STL по дате создания Windows",ClientSize=new Size(620,280),StartPosition=FormStartPosition.CenterParent,Font=Font}){
 var label=new Label{Left=16,Top=14,Width=590,Height=90,Text="Назначение: "+archive+"\\ГГГГ-ММ\\\n"+(sel.Count==0?"Все найденные по фильтру: "+view.Count:"Только отмеченные: "+sel.Count)+"\nУже собранная папка пропускается. Совпадающие имена получат номер."};
 var dates=new CheckBox{Left=16,Top=105,Width=585,Text="Заменить имена датой и временем создания"};
 var moving=new CheckBox{Left=16,Top=140,Width=590,Text="Переместить оригиналы вместо копирования"};
 var warn=new Label{Left=16,Top=172,Width=590,Height=45,ForeColor=Color.Maroon,Text="При переносе старые пути перестанут работать. Отмена переименования не отменяет перенос."};
 dlg.Controls.AddRange(new Control[]{label,dates,moving,warn,new Button{Left=16,Top=225,Width=260,Height=38,Text="Предварительный просмотр",DialogResult=DialogResult.OK}});
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;move=moving.Checked;stamp=dates.Checked;
 }
 var source=view.Where(f=>sel.Count==0||sel.Contains(f.FullName)).ToArray();
 busy=true;bar.Enabled=grid.Enabled=false;rev++;string next=root;
 try{
 status.Text="Подготовка списка и проверка совпадений…";
 var plan=await Task.Run(()=>Monthly(source,archive,stamp));
 var todo=plan.Where(e=>!e.exists).ToList();
 if(todo.Count==0){MessageBox.Show("Нет новых файлов для сбора. Уже есть: "+plan.Count);return;}
 using(var dlg=new Form{Text=archive+"   |   Уже есть, пропущено: "+(plan.Count-todo.Count),Width=1060,Height=610,StartPosition=FormStartPosition.CenterParent}){
 var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,VirtualMode=true};list.Columns.Add("Исходный файл",525);list.Columns.Add("В архиве",480);
 list.RetrieveVirtualItem+=(s,a)=>{var e=todo[a.ItemIndex];a.Item=new ListViewItem(new[]{e.file.FullName,e.dest});};list.VirtualListSize=todo.Count;
 dlg.Controls.Add(list);dlg.Controls.Add(new Button{Dock=DockStyle.Bottom,Height=48,Text=(move?"Переместить оригиналы":"Скопировать")+" • "+todo.Count+" STL • "+(todo.Sum(e=>(double)e.file.Length)/1073741824).ToString("N2")+" ГБ",DialogResult=DialogResult.OK});
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;
 }
 int ok=0,failed=0;string report=Path.Combine(home,"Archive-"+Guid.NewGuid().ToString("N")+".tsv");
 IProgress<string> progress=new Progress<string>(s=>status.Text=s);
 await Task.Run(()=>{using(var w=new StreamWriter(report,false,Encoding.UTF8)){
 w.AutoFlush=true;w.WriteLine("Результат\tОткуда\tКуда");
 foreach(var e in todo){
 string result=move?"Перенос":"Копия";
 try{StoreEntry(e,move);ok++;}catch(Exception ex){failed++;result=ex.Message;}
 w.WriteLine(result+"\t"+e.file.FullName+"\t"+e.dest);
 if((ok+failed)%20==0||ok+failed==1)progress.Report("Обработано "+(ok+failed)+" из "+todo.Count);
 }
 }});
 if(ok>0)next=archive;
 MessageBox.Show("Готово: "+ok+"   Ошибок: "+failed+"   Уже есть: "+(plan.Count-todo.Count)+"\n"+archive+"\nЖурнал: "+report);
 if(ok>0)Process.Start("explorer.exe","\""+archive+"\"");
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 finally{busy=false;bar.Enabled=grid.Enabled=true;if(next!=root)Open(next);else ShowPage();}
}
async void Open(string folder){
 if(busy)return;busy=true;rev++;bar.Enabled=grid.Enabled=false;root=folder;log=Path.Combine(home,Key(root)+".tsv");Text="STL Gallery 2.2 • CNC TECH LLC Armenia   |   "+root;status.Text="Поиск STL во вложенных папках…";files.Clear();sel.Clear();query.Clear();skipped=0;
 await Task.Run(()=>Scan(new DirectoryInfo(folder)));
 files=files.OrderByDescending(f=>f.CreationTimeUtc).ThenBy(f=>f.FullName).ToList();busy=false;bar.Enabled=grid.Enabled=true;Filter();
}
static string Stamp(FileInfo f){return f.CreationTime.ToString("yyyy-MM-dd_HH-mm-ss",CultureInfo.InvariantCulture);}
void Filter(){if(busy)return;view=Sorted(files.Where(f=>(f.FullName+" "+Stamp(f)).IndexOf(query.Text,StringComparison.OrdinalIgnoreCase)>=0),sortBox.SelectedIndex);page=0;ShowPage();}
void Info(){status.Text=String.Format("  STL: {0}    По фильтру: {1}    Страница {2} из {3}    Отмечено: {4}    Ошибок обхода: {5}    •    Щелчок по модели открывает папку",files.Count,view.Count,page+1,Math.Max(1,(view.Count+size-1)/size),sel.Count,skipped);}
async void ShowPage(){
 int id=++rev;grid.SuspendLayout();while(grid.Controls.Count>0){var card=grid.Controls[0];var pic=(PictureBox)card.Controls[0];if(pic.Image!=null)pic.Image.Dispose();card.Dispose();}
 grid.AutoScrollPosition=Point.Empty;
 var jobs=new List<Tuple<FileInfo,PictureBox>>();
 foreach(var f in view.Skip(page*size).Take(size)){
 var card=new Panel{Width=210,Height=239,BackColor=Color.White,Margin=new Padding(5)};
 var pic=new PictureBox{Left=0,Top=0,Width=210,Height=177,SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand,BackColor=Color.FromArgb(238,243,247)};
 pic.Click+=delegate{try{Process.Start("explorer.exe","/select,\""+f.FullName+"\"");}catch(Exception ex){MessageBox.Show(ex.Message);}};
 var check=new CheckBox{Left=6,Top=179,Width=201,Height=28,Text=f.Name,UseMnemonic=false,AutoEllipsis=true,Checked=sel.Contains(f.FullName)};
 check.CheckedChanged+=delegate{if(check.Checked)sel.Add(f.FullName);else sel.Remove(f.FullName);Info();};
 var label=new Label{Left=6,Top=208,Width=204,Height=28,Text=(sortBox.SelectedIndex==2||sortBox.SelectedIndex==3?f.LastWriteTime:f.CreationTime).ToString("dd.MM.yyyy HH:mm:ss")+"   "+(f.Length/1048576.0).ToString("0.#")+" МБ",ForeColor=Color.Teal,Font=SystemFonts.MessageBoxFont};
 card.Controls.AddRange(new Control[]{pic,check,label});grid.Controls.Add(card);jobs.Add(Tuple.Create(f,pic));
 }grid.ResumeLayout();Info();
 int next=0;Func<Task> work=async delegate{
 while(id==rev&&next<jobs.Count){
 var j=jobs[next++];try{var im=await Task.Run(()=>Thumb(j.Item1));if(id!=rev){im.Dispose();return;}j.Item2.Image=im;}
 catch{if(id==rev)j.Item2.Controls.Add(new Label{Text="Нет эскиза",AutoSize=true});}
 }};
 await Task.WhenAll(work(),work(),work());
}
static List<string[]> Plan(IEnumerable<FileInfo> input){
 var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var rows=new List<string[]>();
 foreach(var f in input){
 int i=1;string to;
 do{to=Path.Combine(f.DirectoryName,Stamp(f)+(i==1?"":"_"+i.ToString("D3"))+f.Extension);i++;}
 while(used.Contains(to)||Directory.Exists(to)||(File.Exists(to)&&!to.Equals(f.FullName,StringComparison.OrdinalIgnoreCase)));
 used.Add(to);if(to!=f.FullName)rows.Add(new[]{f.FullName,to,f.Length.ToString(),f.LastWriteTimeUtc.Ticks.ToString()});
 }return rows;
}
static void MoveStl(string[] row,bool undo){
 string from=row[undo?1:0],to=row[undo?0:1];var f=new FileInfo(from);
 if(!f.Exists||!Plain(f)||!f.Extension.Equals(".stl",StringComparison.OrdinalIgnoreCase)||!Path.GetExtension(to).Equals(".stl",StringComparison.OrdinalIgnoreCase)||f.DirectoryName!=Path.GetDirectoryName(to)||f.Length.ToString()!=row[2]||f.LastWriteTimeUtc.Ticks.ToString()!=row[3])throw new IOException("Файл изменился или недоступен.");
 for(var d=f.Directory;d!=null;d=d.Parent)if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Папка-ссылка");
 File.Move(from,to);try{string suffix=":"+row[3]+":"+row[2];File.Move(Path.Combine(cache,Key(from+suffix)+".png"),Path.Combine(cache,Key(to+suffix)+".png"));}catch{}
}
void Rename(bool undo){
 if(root=="")return;
 try{
 var rows=undo?(File.Exists(log)?File.ReadAllLines(log).Select(x=>x.Split('\t')).ToList():new List<string[]>()):Plan(files.Where(f=>sel.Contains(f.FullName)));
 if(rows.Count==0){MessageBox.Show(undo?"Нет операции для отмены.":"Отметьте файлы. Имена, уже совпадающие с датой, пропускаются.");return;}
 using(var dlg=new Form{Text=(undo?"Возврат имён":"Переименование по дате создания Windows")+" • "+rows.Count,Width=940,Height=580,StartPosition=FormStartPosition.CenterParent}){
 var table=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true};table.Columns.Add("Сейчас",570);table.Columns.Add("Новое имя",315);
 foreach(var r in rows)table.Items.Add(new ListViewItem(new[]{r[undo?1:0],Path.GetFileName(r[undo?0:1])}));
 dlg.Controls.Add(table);dlg.Controls.Add(new Button{Text=undo?"Вернуть прежние имена":"Переименовать • отменить можно только последнюю операцию в этой папке",Dock=DockStyle.Bottom,Height=48,DialogResult=DialogResult.OK});
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;}
 rev++;int ok=0;var pending=new List<string>();string err="";
 using(var writer=undo?null:new StreamWriter(log,false,Encoding.UTF8)){
 foreach(var r in rows){
 try{MoveStl(r,undo);}catch(Exception ex){err=ex.Message;if(undo)pending.Add(string.Join("\t",r));continue;}
 ok++;if(!undo){writer.WriteLine(string.Join("\t",r));writer.Flush();}
 }}
 if(undo)File.WriteAllLines(log,pending,Encoding.UTF8);
 MessageBox.Show("Готово: "+ok+" из "+rows.Count+"\n"+err);Open(root);
 }catch(Exception ex){MessageBox.Show(ex.Message);Open(root);}
}
const string binName="_STL_Trash";
string BinPath(){return Path.Combine(root,binName);}
static void ValidateStl(FileInfo old){
 NoLinks(old.DirectoryName);
 var f=new FileInfo(old.FullName);
 if(!f.Exists||!Plain(f)||!f.Extension.Equals(".stl",StringComparison.OrdinalIgnoreCase)||f.Length!=old.Length||f.LastWriteTimeUtc!=old.LastWriteTimeUtc||f.CreationTimeUtc!=old.CreationTimeUtc)throw new IOException("Файл изменён или недоступен");
}
class Pair{public FileInfo file,keep;}
static List<Pair> Copies(List<FileInfo> input,Action<int,int> progress,out int errors){
 errors=0;var candidates=input.Where(f=>f.Length>0).GroupBy(f=>f.Length).Where(g=>g.Count()>1).SelectMany(g=>g).ToList();
 var seen=new Dictionary<string,FileInfo>();var result=new List<Pair>();int i=0;
 foreach(var f in candidates.OrderByDescending(x=>x.FullName.IndexOf(@"\STL_Archive\",StringComparison.OrdinalIgnoreCase)>=0).ThenBy(x=>x.CreationTimeUtc).ThenBy(x=>x.FullName,StringComparer.OrdinalIgnoreCase)){
 if(++i%10==0||i==1)progress(i,candidates.Count);
 try{
 ValidateStl(f);string hash;
 using(var h=SHA256.Create())using(var stream=File.OpenRead(f.FullName))hash=BitConverter.ToString(h.ComputeHash(stream));
 FileInfo keep;if(seen.TryGetValue(hash,out keep))result.Add(new Pair{file=f,keep=keep});else seen.Add(hash,f);
 }catch{errors++;}
 }return result;
}
static bool Identical(Stream a,Stream b){
 if(a.Length!=b.Length)return false;
 var x=new byte[65536];var y=new byte[x.Length];
 int n;while((n=a.Read(x,0,x.Length))>0){if(b.Read(y,0,n)!=n)return false;for(int i=0;i<n;i++)if(x[i]!=y[i])return false;}
 return b.ReadByte()==-1;
}
static string TargetPath(string scope,string batch,FileInfo f){
 string prefix=scope.TrimEnd('\\')+"\\";
 if(!f.FullName.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new IOException();
 return Path.Combine(batch,f.FullName.Substring(prefix.Length));
}
static void Discard(Pair row,string scope,string batch){
 var f=row.file;ValidateStl(f);
 string target=TargetPath(scope,batch,f);
 string folder=Path.GetDirectoryName(target);NoLinks(folder);Directory.CreateDirectory(folder);NoLinks(folder);
 if(row.keep==null){File.Move(f.FullName,target);return;}
 ValidateStl(row.keep);
 using(var keep=File.OpenRead(row.keep.FullName))
 using(var src=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
 if(!Identical(src,keep))throw new IOException("Содержимое различается");
 ValidateStl(f);File.Move(f.FullName,target);
 }
}
async void Review(bool duplicates){
 if(busy||view.Count==0){MessageBox.Show("Откройте папку с моделями.");return;}
 if(root.Split('\\').Any(x=>x.Equals(binName,StringComparison.OrdinalIgnoreCase)))return;
 var input=view.ToList();int errors=0;busy=true;bar.Enabled=grid.Enabled=false;rev++;
 var removed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 try{
 var rows=new List<Pair>();
 if(duplicates){
 status.Text="Сравнение STL по содержимому…";
 IProgress<string> p=new Progress<string>(x=>status.Text=x);
 rows=await Task.Run(()=>Copies(input,(i,n)=>p.Report("Сравнение STL: "+i+" / "+n),out errors));
 }else rows=input.Where(f=>sel.Contains(f.FullName)).Select(f=>new Pair{file=f}).ToList();
 if(rows.Count==0){MessageBox.Show(duplicates?"Точных копий не найдено. Ошибок чтения: "+errors:"Отметьте модели галочками под изображениями.");return;}
 using(var dlg=new Form{Text=duplicates?"Точные дубликаты • "+rows.Count+" • Ошибок чтения: "+errors:"Удаление вручную",Width=1100,Height=640,StartPosition=FormStartPosition.CenterParent,Font=Font}){
 var table=new ListView{Dock=DockStyle.Fill,CheckBoxes=true,View=View.Details,FullRowSelect=true,ShowItemToolTips=true};
 table.Columns.Add("В корзину",duplicates?480:935);table.Columns.Add("МБ",88);if(duplicates)table.Columns.Add("Останется",480);
 foreach(var row in rows){
 string keep=row.keep==null?"":row.keep.FullName;
 table.Items.Add(new ListViewItem(new[]{row.file.FullName,(row.file.Length/1048576.0).ToString("N2"),keep}){Checked=!duplicates,Tag=row,ToolTipText=row.file.FullName+"\n"+keep});}
 var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true};
 var yes=new Button{Text="Отметить все",AutoSize=true};var no=new Button{Text="Снять всё",AutoSize=true};var go=new Button{Text="В корзину…",AutoSize=true};
 yes.Click+=delegate{foreach(ListViewItem i in table.Items)i.Checked=true;};no.Click+=delegate{foreach(ListViewItem i in table.Items)i.Checked=false;};
 go.Click+=delegate{if(table.CheckedItems.Count>0)dlg.DialogResult=DialogResult.OK;};
 bottom.Controls.AddRange(new Control[]{yes,no,go});
 dlg.Controls.Add(table);dlg.Controls.Add(bottom);dlg.Controls.Add(new Label{Dock=DockStyle.Top,Height=63,Text=(duplicates?"Отметьте лишние копии слева. Перед переносом программа повторно сравнит файлы.":"Ручной выбор. В списке могут быть единственные экземпляры моделей.")+"\nКорзина галереи: "+BinPath()+"\nМесто на диске освободится только после очистки корзины."});
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;
 rows=table.CheckedItems.Cast<ListViewItem>().Select(i=>(Pair)i.Tag).ToList();
 }
 if(MessageBox.Show("Переместить в корзину галереи: "+rows.Count+" STL ("+(rows.Sum(x=>(double)x.file.Length)/1073741824).ToString("N2")+" ГБ)?\n"+BinPath()+(duplicates?"":"\nРучное удаление допускает перенос единственной копии."),"Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 string batch=Path.Combine(BinPath(),DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,5));
 string error="";status.Text="Проверка и перенос…";
 await Task.Run(()=>{foreach(var row in rows)try{Discard(row,root,batch);removed.Add(row.file.FullName);}catch(Exception ex){error=ex.Message;}});
 MessageBox.Show("В корзине: "+removed.Count+"   Пропущено: "+(rows.Count-removed.Count)+"\n"+error);
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 finally{busy=false;bar.Enabled=grid.Enabled=true;files.RemoveAll(f=>removed.Contains(f.FullName));view.RemoveAll(f=>removed.Contains(f.FullName));sel.ExceptWith(removed);page=Math.Min(page,Math.Max(0,(view.Count-1)/size));ShowPage();}
}
void Trash(){
 if(root==""||!Directory.Exists(BinPath())){MessageBox.Show("Откройте ту же исходную папку или диск, где удаляли модели. Здесь корзина не найдена.");return;}
 try{NoLinks(BinPath());Process.Start("explorer.exe","\""+BinPath()+"\"");}catch(Exception ex){MessageBox.Show(ex.Message);}
}
void Btn(string text,Action act){var b=new Button{AutoSize=true,Text=text,Height=34};b.Click+=delegate{act();};bar.Controls.Add(b);}
Gallery(){
 Text="STL Gallery 2.2 • CNC TECH LLC Armenia";Font=new Font("Segoe UI",10);WindowState=FormWindowState.Maximized;Width=1150;Height=750;
 Controls.Add(grid);Controls.Add(status);Controls.Add(bar);
 Btn("Открыть папку",delegate{using(var d=new FolderBrowserDialog{ShowNewFolderButton=false})if(d.ShowDialog()==DialogResult.OK)Open(d.SelectedPath);});
 Btn("Диск D:",delegate{if(Directory.Exists(@"D:\"))Open(@"D:\");else MessageBox.Show("Диск D: недоступен.");});Btn("Собрать по месяцам…",Collect);Btn("Найти дубликаты",()=>Review(true));Btn("Удалить отмеченные…",()=>Review(false));Btn("Открыть корзину",Trash);Btn("◀",delegate{if(page>0){page--;ShowPage();}});Btn("▶",delegate{if((page+1)*size<view.Count){page++;ShowPage();}});
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 sortBox.Items.AddRange(new object[]{"Создание • сначала новые","Создание • сначала старые","Изменение • сначала новые","Изменение • сначала старые","Размер • сначала большие","Размер • сначала маленькие"});
 sortBox.SelectedIndex=0;sortBox.SelectedIndexChanged+=delegate{Filter();};
 bar.Controls.Add(sortBox);Btn("Ярлык на рабочий стол",Shortcut);bar.Controls.Add(new Label{Text="Поиск",AutoSize=true,Padding=new Padding(0,5,0,0)});bar.Controls.Add(query);query.TextChanged+=delegate{sel.Clear();Filter();};
 Btn("Выбрать все найденные",delegate{sel.Clear();foreach(var f in view)sel.Add(f.FullName);ShowPage();});Btn("Снять всё",delegate{sel.Clear();ShowPage();});
 Btn("Переименовать…",()=>Rename(false));Btn("Отменить переименование…",()=>Rename(true));
 status.Text="  Выберите папку со сканами. Поиск по имени, пути или дате ГГГГ-ММ-ДД.";FormClosing+=(sender,e)=>{if(busy){e.Cancel=true;return;}rev++;};
}
[STAThread]static void Main(string[] args){
 Application.EnableVisualStyles();Directory.CreateDirectory(cache);
Application.Run(new Gallery());}}

