using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace JAPZ.Studio;
public class ScrollAd {
 public string Message {get;set;}="";
 public string Image {get;set;}="";
 public bool Enabled {get;set;}=true;
 public int ImageHeight {get;set;}=70;
 public int FontSize {get;set;}=30;
 public int Speed {get;set;}=100;
 public override string ToString()=> $"{(Enabled?"ON":"OFF")} | {Message}";
}
public class FolderProgramme {
 public string Name {get;set;}="Programme";
 public string From {get;set;}="09:00";
 public string To {get;set;}="10:00";
 public bool Enabled {get;set;}=true;
 public List<string> Files {get;set;}=new();
 public override string ToString()=> $"{(Enabled?"ON":"OFF")} | {From} – {To} | {Name} ({Files.Count} videos)";
}
public partial class MainWindow {
 static bool TryClock(string s,out TimeSpan value)=>TimeSpan.TryParseExact(s,@"hh\:mm",CultureInfo.InvariantCulture,out value)&&value>=TimeSpan.Zero&&value<TimeSpan.FromDays(1);
 void LShapeManager_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var rows=c.Schedule.Where(x=>x.Type is "L-shape image" or "L-shape video").ToList();
 var p=new StackPanel{Margin=new Thickness(16)};var list=new ListBox{Height=180,DisplayMemberPath="Display"};p.Children.Add(list);
 var media=new TextBox();var time=new TextBox{Text="18:00"};var duration=new TextBox{Text="30"};var date=new DatePicker();var day=new ComboBox{ItemsSource=new[]{"Daily","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday","Sunday"},SelectedIndex=0};
 p.Children.Add(new TextBlock{Text="Image or video advertisement"});p.Children.Add(media);p.Children.Add(GraphicsButton("Browse media",()=>{var d=new OpenFileDialog{Filter="Advertisement media|*.png;*.jpg;*.jpeg;*.bmp;*.mp4;*.mov;*.mkv;*.avi"};if(d.ShowDialog()==true)media.Text=d.FileName;}));
 p.Children.Add(new TextBlock{Text="Start time (HH:mm)"});p.Children.Add(time);p.Children.Add(new TextBlock{Text="Duration seconds"});p.Children.Add(duration);p.Children.Add(new TextBlock{Text="Repeat day / optional exact date"});p.Children.Add(day);p.Children.Add(date);
 void Refresh(int i){list.ItemsSource=null;list.ItemsSource=rows;list.SelectedIndex=rows.Count==0?-1:Math.Clamp(i,0,rows.Count-1);}
 list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is TimedEvent t){media.Text=t.Value;time.Text=t.Time;duration.Text=t.Duration.ToString();day.SelectedItem=t.Day;date.SelectedDate=t.Date;}};
 void Add(bool replace){if(!TryClock(time.Text,out _)||!File.Exists(media.Text)||!int.TryParse(duration.Text,out var n)||n<1||n>86400){MessageBox.Show("Select a media file, valid time and duration (1–86400 seconds).");return;}var image=new[]{".png",".jpg",".jpeg",".bmp"}.Contains(Path.GetExtension(media.Text).ToLowerInvariant());var ev=new TimedEvent{Type=image?"L-shape image":"L-shape video",Value=media.Text,Time=time.Text,Duration=n,Day=day.SelectedItem as string??"Daily",Date=date.SelectedDate};var i=list.SelectedIndex;if(replace&&i>=0){rows[i]=ev;Refresh(i);}else{rows.Add(ev);Refresh(rows.Count-1);}}
 var bar=new WrapPanel();p.Children.Add(bar);bar.Children.Add(GraphicsButton("Add advertisement",()=>Add(false)));bar.Children.Add(GraphicsButton("Update selected",()=>Add(true)));bar.Children.Add(GraphicsButton("Remove selected",()=>{var i=list.SelectedIndex;if(i>=0){rows.RemoveAt(i);Refresh(i);}}));bar.Children.Add(GraphicsButton("Visual layout editor",()=>VisualLShape_Click(sender,e)));
 var w=new Window{Owner=this,Title="JAPZ | L-shape advertisement schedule",Width=750,Height=720,Content=new ScrollViewer{Content=p},WindowStartupLocation=WindowStartupLocation.CenterOwner};
 p.Children.Add(GraphicsButton("Save advertisement schedule",()=>{if(!CanConfigure())return;c.Schedule=c.Schedule.Where(x=>x.Type is not ("L-shape image" or "L-shape video")).Concat(rows).ToList();SaveData();RefreshLists();w.Close();}));Refresh(0);w.ShowDialog();
 }
 void ScrollingAds_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var rows=c.ScrollAds.Select(x=>new ScrollAd{Message=x.Message,Image=x.Image,Enabled=x.Enabled,ImageHeight=x.ImageHeight,FontSize=x.FontSize,Speed=x.Speed}).ToList();
 var p=new StackPanel{Margin=new Thickness(16)};var list=new ListBox{Height=115};p.Children.Add(list);
 var msg=new TextBox{AcceptsReturn=false};var file=new TextBox();var on=new CheckBox{Content="Enable this scrolling advertisement",IsChecked=true};
 var ih=new Slider{Minimum=10,Maximum=220,Value=70};var fs=new Slider{Minimum=12,Maximum=70,Value=30};var speed=new Slider{Minimum=25,Maximum=400,Value=100};
 var screen=new Grid{Width=640,Height=360,Background=Brushes.Black,ClipToBounds=true};var band=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};var img=new Image{Stretch=Stretch.Fill};var text=new TextBlock{Foreground=Brushes.White,Background=Brushes.DarkSlateGray};band.Children.Add(img);band.Children.Add(text);screen.Children.Add(band);p.Children.Add(screen);
 void Draw(){img.Height=ih.Value/2;img.Visibility=File.Exists(file.Text)?Visibility.Visible:Visibility.Collapsed;text.Text=msg.Text;text.FontSize=fs.Value/2;}
 msg.TextChanged+=(_,_)=>Draw();file.TextChanged+=(_,_)=>{ShowImage(img,file.Text);Draw();};ih.ValueChanged+=(_,_)=>Draw();fs.ValueChanged+=(_,_)=>Draw();
 p.Children.Add(on);p.Children.Add(new TextBlock{Text="Full-width image (optional)"});p.Children.Add(file);p.Children.Add(GraphicsButton("Browse image",()=>{var f=PickImage();if(f!=null)file.Text=f;}));p.Children.Add(new TextBlock{Text="Scrolling message below image"});p.Children.Add(msg);
 p.Children.Add(new TextBlock{Text="Image height"});p.Children.Add(ih);p.Children.Add(new TextBlock{Text="Text size"});p.Children.Add(fs);p.Children.Add(new TextBlock{Text="Scroll speed (pixels/second)"});p.Children.Add(speed);
 void Refresh(int i){list.ItemsSource=null;list.ItemsSource=rows;list.SelectedIndex=rows.Count==0?-1:Math.Clamp(i,0,rows.Count-1);}
 list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is ScrollAd a){msg.Text=a.Message;file.Text=a.Image;on.IsChecked=a.Enabled;ih.Value=a.ImageHeight;fs.Value=a.FontSize;speed.Value=a.Speed;}Draw();};
 void Store(bool replace){if(string.IsNullOrWhiteSpace(msg.Text)||(!string.IsNullOrWhiteSpace(file.Text)&&!File.Exists(file.Text))){MessageBox.Show("Enter a message and select a valid image if needed.");return;}var a=new ScrollAd{Message=msg.Text,Image=file.Text,Enabled=on.IsChecked==true,ImageHeight=(int)ih.Value,FontSize=(int)fs.Value,Speed=(int)speed.Value};if(replace&&list.SelectedIndex>=0){var i=list.SelectedIndex;rows[i]=a;Refresh(i);}else{rows.Add(a);Refresh(rows.Count-1);}}
 var bar=new WrapPanel();p.Children.Add(bar);bar.Children.Add(GraphicsButton("Add scrolling ad",()=>Store(false)));bar.Children.Add(GraphicsButton("Update selected",()=>Store(true)));bar.Children.Add(GraphicsButton("Remove",()=>{var i=list.SelectedIndex;if(i>=0){rows.RemoveAt(i);Refresh(i);}}));bar.Children.Add(GraphicsButton("Move up",()=>{var i=list.SelectedIndex;if(i>0){(rows[i],rows[i-1])=(rows[i-1],rows[i]);Refresh(i-1);}}));bar.Children.Add(GraphicsButton("Move down",()=>{var i=list.SelectedIndex;if(i>=0&&i<rows.Count-1){(rows[i],rows[i+1])=(rows[i+1],rows[i]);Refresh(i+1);}}));
 var w=new Window{Owner=this,Title="JAPZ | Scrolling advertisement sequence",Width=750,Height=850,Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},WindowStartupLocation=WindowStartupLocation.CenterOwner};
 p.Children.Add(GraphicsButton("Save scrolling advertisement list",()=>{if(!CanConfigure())return;c.ScrollAds=rows;ApplyGraphicChanges(sender,e);w.Close();}));Refresh(0);Draw();w.ShowDialog();
 }
 void FolderScheduler_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;var c=selected;
 var rows=c.FolderSchedule.Select(x=>new FolderProgramme{Name=x.Name,From=x.From,To=x.To,Enabled=x.Enabled,Files=x.Files.ToList()}).ToList();var p=new StackPanel{Margin=new Thickness(16)};
 var list=new ListBox{Height=130};p.Children.Add(list);
 var name=new TextBox();var from=new TextBox{Text="09:00"};var to=new TextBox{Text="10:00"};var active=new CheckBox{Content="Enable daily time slot",IsChecked=true};var files=new ListBox{Height=150};var paths=new List<string>();
 p.Children.Add(new TextBlock{Text="Programme folder / group name"});p.Children.Add(name);p.Children.Add(new TextBlock{Text="From HH:mm"});p.Children.Add(from);p.Children.Add(new TextBlock{Text="To HH:mm (same day)"});p.Children.Add(to);p.Children.Add(active);p.Children.Add(files);
 void RefreshFiles(){files.ItemsSource=null;files.ItemsSource=paths;}
 void Refresh(int i){list.ItemsSource=null;list.ItemsSource=rows;list.SelectedIndex=rows.Count==0?-1:Math.Clamp(i,0,rows.Count-1);}
 list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is FolderProgramme f){name.Text=f.Name;from.Text=f.From;to.Text=f.To;active.IsChecked=f.Enabled;paths=f.Files.ToList();RefreshFiles();}};
 var bar=new WrapPanel();p.Children.Add(bar);
 bar.Children.Add(GraphicsButton("Add folder",()=>{var d=new OpenFolderDialog();if(d.ShowDialog()!=true)return;try{var ext=new[]{".mp4",".mkv",".mov",".avi",".ts",".mxf",".webm"};paths.AddRange(Directory.EnumerateFiles(d.FolderName).Where(x=>ext.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderBy(x=>x));if(string.IsNullOrWhiteSpace(name.Text))name.Text=Path.GetFileName(d.FolderName);RefreshFiles();}catch(Exception ex){MessageBox.Show(ex.Message);}}));
 bar.Children.Add(GraphicsButton("Add videos",()=>{var d=new OpenFileDialog{Multiselect=true,Filter="Video files|*.mp4;*.mkv;*.mov;*.avi;*.ts;*.mxf;*.webm"};if(d.ShowDialog()==true){paths.AddRange(d.FileNames);RefreshFiles();}}));bar.Children.Add(GraphicsButton("Remove video",()=>{if(files.SelectedIndex>=0){paths.RemoveAt(files.SelectedIndex);RefreshFiles();}}));
 void Store(bool replace){if(!TryClock(from.Text,out var a)||!TryClock(to.Text,out var b)||a>=b||paths.Count==0||string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show("Enter a group name, videos and same-day From/To times.");return;}var row=new FolderProgramme{Name=name.Text,From=from.Text,To=to.Text,Enabled=active.IsChecked==true,Files=paths.ToList()};if(replace&&list.SelectedIndex>=0){var i=list.SelectedIndex;rows[i]=row;Refresh(i);}else{rows.Add(row);Refresh(rows.Count-1);}}
 var slots=new WrapPanel();p.Children.Add(slots);slots.Children.Add(GraphicsButton("New group",()=>{list.SelectedIndex=-1;name.Text="";paths=new();RefreshFiles();}));slots.Children.Add(GraphicsButton("Add time slot",()=>Store(false)));slots.Children.Add(GraphicsButton("Update selected slot",()=>Store(true)));slots.Children.Add(GraphicsButton("Remove time slot",()=>{var i=list.SelectedIndex;if(i>=0){rows.RemoveAt(i);Refresh(i);}}));
 var w=new Window{Owner=this,Title="JAPZ | Daily folder programme scheduler",Width=780,Height=780,Content=new ScrollViewer{Content=p},WindowStartupLocation=WindowStartupLocation.CenterOwner};
 p.Children.Add(GraphicsButton("Save folder schedule",()=>{if(!CanConfigure())return;var sorted=rows.Where(x=>x.Enabled).OrderBy(x=>x.From,StringComparer.Ordinal).ToArray();for(int i=1;i<sorted.Length;i++){if(string.CompareOrdinal(sorted[i].From,sorted[i-1].To)<0){MessageBox.Show("Enabled time slots must not overlap.");return;}}c.FolderSchedule=rows;SaveData();w.Close();}));Refresh(0);w.ShowDialog();
 }
 static FolderProgramme? CurrentFolder(ChannelProfile c,DateTime time)=>c.FolderSchedule.FirstOrDefault(x=>x.Enabled&&TryClock(x.From,out var a)&&TryClock(x.To,out var b)&&time.TimeOfDay>=a&&time.TimeOfDay<b&&x.Files.Any(File.Exists));
}
