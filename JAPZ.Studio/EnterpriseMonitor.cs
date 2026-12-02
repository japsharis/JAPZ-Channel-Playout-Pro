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
  var performance=new TextBlock{Foreground=Brushes.White,Margin=new Thickness(20,4,20,8)};
  DockPanel.SetDock(performance,Dock.Top);panel.Children.Insert(panel.Children.Count-1,performance);
  var gpu=new TextBlock{Foreground=Brushes.White,Margin=new Thickness(20,4,20,8),Text="GPU: sampling..."};
  DockPanel.SetDock(gpu,Dock.Top);panel.Children.Insert(panel.Children.Count-1,gpu);
  bool gpuBusy=false;var gpuNext=DateTime.MinValue;bool closed=false;
  async void SampleGpu(){
   if(gpuBusy||closed||DateTime.UtcNow<gpuNext)return;gpuBusy=true;
   try{
    var info=new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
    foreach(var arg in new[]{"-NoProfile","-NonInteractive","-Command","$ErrorActionPreference='Stop'; $s=(Get-Counter '\\GPU Engine(*)\\Utilization Percentage').CounterSamples; $s | Group-Object { ($_.InstanceName -replace '^pid_[0-9]+_','') } | ForEach-Object { ($_.Group | Measure-Object CookedValue -Sum).Sum } | Measure-Object -Maximum | Select-Object -ExpandProperty Maximum"})info.ArgumentList.Add(arg);
    using var proc=System.Diagnostics.Process.Start(info)!;var output=proc.StandardOutput.ReadToEndAsync();var err=proc.StandardError.ReadToEndAsync();using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(8));
    try{await proc.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){proc.Kill(true);throw;}
    var value=await output;await err;
    if(proc.ExitCode!=0||!double.TryParse(value.Trim(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.CurrentCulture,out var load))throw new Exception();
    if(!closed)gpu.Text=$"GPU busiest engine (system-wide): {Math.Clamp(load,0,100):F1}%";
   }catch{if(!closed)gpu.Text="GPU utilization unavailable (Windows GPU counters required)";}
   finally{gpuBusy=false;gpuNext=DateTime.UtcNow.AddSeconds(5);}
  }
  var lastTime=DateTime.UtcNow;var lastCpu=TimeSpan.Zero;var encoderCpu=new System.Collections.Generic.Dictionary<int,TimeSpan>();
  var previous=new System.Collections.Generic.HashSet<string>();
  var history=new Button{Content="OPEN INCIDENT HISTORY",Margin=new Thickness(20,4,20,8)};
  DockPanel.SetDock(history,Dock.Top);panel.Children.Insert(panel.Children.Count-1,history);
  var incidentPath=System.IO.Path.Combine(directory,"broadcast-incidents.tsv");
  history.Click+=(_,_)=>{try{var contents=System.IO.File.Exists(incidentPath)?System.IO.File.ReadAllText(incidentPath):"No incidents recorded.";new Window{Owner=this,Title="Broadcast incident history (UTC)",Width=850,Height=500,Content=new TextBox{Text=contents,IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto}}.Show();}catch(Exception ex){MessageBox.Show(ex.Message);}};

  var w=new Window{Title="JAPZ V5 | Multi-channel monitoring",Width=1150,Height=620,Owner=this,Content=panel};
  enterpriseMonitor=w;
  var refresh=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  void Update(){SampleGpu();
  try{using var self=System.Diagnostics.Process.GetCurrentProcess();var now=DateTime.UtcNow;var cpu=self.TotalProcessorTime;var elapsed=(now-lastTime).TotalSeconds;var percent=lastCpu==TimeSpan.Zero||elapsed<=0?0:Math.Clamp((cpu-lastCpu).TotalSeconds/elapsed/Environment.ProcessorCount*100,0,100);lastCpu=cpu;lastTime=now;
  var drive=new System.IO.DriveInfo(System.IO.Path.GetPathRoot(directory)!);
  var nextCpu=new System.Collections.Generic.Dictionary<int,TimeSpan>();double encoderPercent=0;long encoderRam=0;
  foreach(var run in running.Values){try{var proc=run.Process;if(proc==null||proc.HasExited)continue;proc.Refresh();var total=proc.TotalProcessorTime;nextCpu[proc.Id]=total;if(elapsed>0&&encoderCpu.TryGetValue(proc.Id,out var prior))encoderPercent+=Math.Max(0,(total-prior).TotalSeconds/elapsed/Environment.ProcessorCount*100);encoderRam+=proc.WorkingSet64;}catch{}}
  encoderCpu=nextCpu;
  performance.Text=$"Encoder CPU: {encoderPercent:F1}%  |  Encoder RAM: {encoderRam/1048576.0:F0} MB  |  Studio CPU: {percent:F1}%  |  Studio RAM: {self.WorkingSet64/1048576.0:F0} MB  |  Free disk: {drive.AvailableFreeSpace/1073741824.0:F1} GB  |  Active channels: {running.Count}";
  }catch{performance.Text="Performance metrics unavailable";}
  var alarms=new System.Collections.Generic.HashSet<string>();grid.ItemsSource=profiles.Where(c=>enterpriseUser?.CanAccessChannel(c.Name)==true).Select(c=>{
   running.TryGetValue(c,out var r);
   var active=r?.Process!=null&&!r.Process.HasExited;
   var age=r!=null&&System.IO.File.Exists(r.Frame)?(DateTime.UtcNow-System.IO.File.GetLastWriteTimeUtc(r.Frame)).TotalSeconds:double.PositiveInfinity;
   if(active&&r!=null){if(r.BlackSignal)alarms.Add(c.Name+":black");if(r.FrozenSignal)alarms.Add(c.Name+":freeze");if(r.SilentSignal)alarms.Add(c.Name+":silence");if(age>=5)alarms.Add(c.Name+":stale");}
   return new {Channel=c.Name,State=active?"ENCODING":"OFF AIR",Confidence=active?(age<5?"FRESH":"NO RECENT FRAME"):"—",Alarms=active&&r!=null?string.Join(" | ",new[]{r.BlackSignal?"BLACK VIDEO":"",r.FrozenSignal?"FROZEN VIDEO":"",r.SilentSignal?"AUDIO SILENCE":"",age>=5?"SIGNAL STALE":""}.Where(x=>x.Length>0).DefaultIfEmpty("NORMAL")):"—",Programme=r==null?"—":System.IO.Path.GetFileName(r.Clip),Left=r==null?"—":r.Left.ToString("F1")+" dB",Right=r==null?"—":r.Right.ToString("F1")+" dB",Queued=c.Files.Count};
  }).ToArray();if(audible.IsChecked==true&&alarms.Except(previous).Any())System.Media.SystemSounds.Exclamation.Play();previous=alarms;}
  refresh.Tick+=(_,_)=>Update();w.Closed+=(_,_)=>{closed=true;refresh.Stop();enterpriseMonitor=null;};Update();refresh.Start();w.Show();
 }
}
