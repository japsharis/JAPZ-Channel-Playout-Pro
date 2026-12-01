using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace JAPZ.Studio;
public partial class MainWindow {
 Window? enterpriseMonitor;
 void EnterpriseMonitor_Click(object sender,RoutedEventArgs e) {
  if(enterpriseMonitor!=null){enterpriseMonitor.Activate();return;}
  var grid=new DataGrid{IsReadOnly=true,AutoGenerateColumns=true,CanUserAddRows=false,Margin=new Thickness(16),FontSize=15};
  grid.LoadingRow+=(_,e)=>{
   var alarm=e.Row.Item?.GetType().GetProperty("Alarms")?.GetValue(e.Row.Item)?.ToString()??"—";
   e.Row.Background=alarm=="NORMAL"?new SolidColorBrush(Color.FromRgb(20,65,45)):alarm=="—"?new SolidColorBrush(Color.FromRgb(45,49,57)):alarm.Contains("BLACK VIDEO")||alarm.Contains("FROZEN VIDEO")?new SolidColorBrush(Color.FromRgb(125,35,42)):new SolidColorBrush(Color.FromRgb(112,75,22));
   e.Row.Foreground=Brushes.White;
  };
  var panel=new DockPanel{Background=new SolidColorBrush(Color.FromRgb(24,27,33))};
  var title=new TextBlock{Text="JAPZ  /  MULTI-CHANNEL OPERATIONS",Foreground=Brushes.White,FontSize=24,Margin=new Thickness(20),FontWeight=FontWeights.Bold};
  DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);panel.Children.Add(grid);
  var w=new Window{Title="JAPZ V5 | Multi-channel monitoring",Width=1150,Height=620,Owner=this,Content=panel};
  enterpriseMonitor=w;
  var refresh=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  void Update(){grid.ItemsSource=profiles.Select(c=>{
   running.TryGetValue(c,out var r);
   var active=r?.Process!=null&&!r.Process.HasExited;
   var age=r!=null&&System.IO.File.Exists(r.Frame)?(DateTime.UtcNow-System.IO.File.GetLastWriteTimeUtc(r.Frame)).TotalSeconds:double.PositiveInfinity;
   return new {Channel=c.Name,State=active?"ENCODING":"OFF AIR",Confidence=active?(age<5?"FRESH":"NO RECENT FRAME"):"—",Alarms=active&&r!=null?string.Join(" | ",new[]{r.BlackSignal?"BLACK VIDEO":"",r.FrozenSignal?"FROZEN VIDEO":"",r.SilentSignal?"AUDIO SILENCE":"",age>=5?"SIGNAL STALE":""}.Where(x=>x.Length>0).DefaultIfEmpty("NORMAL")):"—",Programme=r==null?"—":System.IO.Path.GetFileName(r.Clip),Left=r==null?"—":r.Left.ToString("F1")+" dB",Right=r==null?"—":r.Right.ToString("F1")+" dB",Queued=c.Files.Count};
  }).ToArray();}
  refresh.Tick+=(_,_)=>Update();w.Closed+=(_,_)=>{refresh.Stop();enterpriseMonitor=null;};Update();refresh.Start();w.Show();
 }
}
