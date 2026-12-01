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
  DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
  var audible=new CheckBox{Content="Enable audible alarms",Foreground=Brushes.White,Margin=new Thickness(20,4,20,12),IsChecked=false};
  DockPanel.SetDock(audible,Dock.Top);panel.Children.Add(audible);panel.Children.Add(grid);
  var previous=new System.Collections.Generic.HashSet<string>();
  var history=new Button{Content="OPEN INCIDENT HISTORY",Margin=new Thickness(20,4,20,8)};
  DockPanel.SetDock(history,Dock.Top);panel.Children.Insert(panel.Children.Count-1,history);
  var incidentPath=System.IO.Path.Combine(directory,"broadcast-incidents.tsv");
  history.Click+=(_,_)=>{try{var contents=System.IO.File.Exists(incidentPath)?System.IO.File.ReadAllText(incidentPath):"No incidents recorded.";new Window{Owner=this,Title="Broadcast incident history (UTC)",Width=850,Height=500,Content=new TextBox{Text=contents,IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto}}.Show();}catch(Exception ex){MessageBox.Show(ex.Message);}};

  var w=new Window{Title="JAPZ V5 | Multi-channel monitoring",Width=1150,Height=620,Owner=this,Content=panel};
  enterpriseMonitor=w;
  var refresh=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  void Update(){var alarms=new System.Collections.Generic.HashSet<string>();grid.ItemsSource=profiles.Select(c=>{
   running.TryGetValue(c,out var r);
   var active=r?.Process!=null&&!r.Process.HasExited;
   var age=r!=null&&System.IO.File.Exists(r.Frame)?(DateTime.UtcNow-System.IO.File.GetLastWriteTimeUtc(r.Frame)).TotalSeconds:double.PositiveInfinity;
   if(active&&r!=null){if(r.BlackSignal)alarms.Add(c.Name+":black");if(r.FrozenSignal)alarms.Add(c.Name+":freeze");if(r.SilentSignal)alarms.Add(c.Name+":silence");if(age>=5)alarms.Add(c.Name+":stale");}
   return new {Channel=c.Name,State=active?"ENCODING":"OFF AIR",Confidence=active?(age<5?"FRESH":"NO RECENT FRAME"):"—",Alarms=active&&r!=null?string.Join(" | ",new[]{r.BlackSignal?"BLACK VIDEO":"",r.FrozenSignal?"FROZEN VIDEO":"",r.SilentSignal?"AUDIO SILENCE":"",age>=5?"SIGNAL STALE":""}.Where(x=>x.Length>0).DefaultIfEmpty("NORMAL")):"—",Programme=r==null?"—":System.IO.Path.GetFileName(r.Clip),Left=r==null?"—":r.Left.ToString("F1")+" dB",Right=r==null?"—":r.Right.ToString("F1")+" dB",Queued=c.Files.Count};
  }).ToArray();if(audible.IsChecked==true&&alarms.Except(previous).Any())System.Media.SystemSounds.Exclamation.Play();try{var changes=alarms.Except(previous).Select(x=>DateTime.UtcNow.ToString("O")+"\tSTART\t"+x).Concat(previous.Except(alarms).Select(x=>DateTime.UtcNow.ToString("O")+"\tCLEAR\t"+x)).ToArray();if(changes.Length>0)System.IO.File.AppendAllLines(incidentPath,changes);}catch(Exception ex){Log("Incident history: "+ex.Message);}previous=alarms;}
  refresh.Tick+=(_,_)=>Update();w.Closed+=(_,_)=>{refresh.Stop();enterpriseMonitor=null;};Update();refresh.Start();w.Show();
 }
}
