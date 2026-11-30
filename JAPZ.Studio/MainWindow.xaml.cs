using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace JAPZ.Studio;

public class ChannelProfile {
 public string Name {get;set;}="New Channel";
 public string Output {get;set;}="udp://127.0.0.1:5000";
 public string Logo {get;set;}="";
 public string Ticker {get;set;}="";
 public List<string> Files {get;set;}=new();
 public List<TimedEvent> Schedule {get;set;}=new();
 public override string ToString()=>Name;
}
public class TimedEvent {
 public string Time {get;set;}="18:00";
 public string Type {get;set;}="Montage";
 public string Value {get;set;}="";
 public string Display=>$"{Time}   |   {Type}   |   {Value}";
}
public partial class MainWindow : Window {
 readonly string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JAPZ Studio V3");
 readonly List<ChannelProfile> profiles=new();
 readonly Dictionary<ChannelProfile,ChannelRun> running=new();
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
 string ffmpeg="";
 bool loading=false;
 ChannelProfile? selected;
 sealed class ChannelRun {
  public Process? Process;
  public int Index;
  public string Clip="";
  public DateTime Started;
  public string LastError="";
  public bool Skip;
  public HashSet<string> PlayedEvents=new();
 }
 public MainWindow(){
  InitializeComponent();
  Directory.CreateDirectory(directory);
  ffmpeg=Path.Combine(AppContext.BaseDirectory,"bin","ffmpeg.exe");
  EngineStatus.Text=File.Exists(ffmpeg)?"FFmpeg bundled and ready":"FFmpeg is missing from the installer";
  try {var file=Path.Combine(directory,"channels.json");if(File.Exists(file)) profiles.AddRange(JsonSerializer.Deserialize<List<ChannelProfile>>(File.ReadAllText(file))??new());} catch(Exception ex){Diagnostic.Text="Configuration error: "+ex.Message;}
  if(profiles.Count==0) profiles.Add(new ChannelProfile{Name="JAPZ TV HD"});
  foreach(var p in profiles) Channels.Items.Add(p);
  Channels.SelectedIndex=0; EventType.SelectedIndex=0;
  timer.Tick+=Timer_Tick; timer.Start();
  Closing+=(_,_)=>{foreach(var r in running.Values) StopProcess(r);};
 }
 void SaveData(){try {File.WriteAllText(Path.Combine(directory,"channels.json"),JsonSerializer.Serialize(profiles,new JsonSerializerOptions{WriteIndented=true}));}catch(Exception ex){Diagnostic.Text=ex.Message;}}
 void Channels_SelectionChanged(object sender,SelectionChangedEventArgs e){
  if(loading)return;
  if(selected!=null) ApplyFields();
  selected=Channels.SelectedItem as ChannelProfile;
  loading=true;
  Playlist.ItemsSource=null;Events.ItemsSource=null;
  if(selected!=null){ChannelName.Text=selected.Name;OutputUrl.Text=selected.Output;LogoPath.Text=selected.Logo;TickerText.Text=selected.Ticker;RefreshLists();}
  loading=false;UpdateStatus();
 }
 void RefreshLists(){if(selected==null)return;Playlist.ItemsSource=null;Playlist.ItemsSource=selected.Files.Select(f=>new MediaItem(f)).ToList();Events.ItemsSource=null;Events.ItemsSource=selected.Schedule.ToList();}
 record MediaItem(string Path){public string Name=>System.IO.Path.GetFileName(Path);}
 void ApplyFields(){if(selected==null)return;selected.Name=ChannelName.Text.Trim();selected.Output=OutputUrl.Text.Trim();selected.Logo=LogoPath.Text.Trim();selected.Ticker=TickerText.Text;}
 void Save_Click(object sender,RoutedEventArgs e){if(selected==null)return;ApplyFields();SaveData();Channels.Items.Refresh();Diagnostic.Text="Channel settings saved.";}
 void NewChannel_Click(object sender,RoutedEventArgs e){ApplyFields();var p=new ChannelProfile{Name="JAPZ Channel "+(profiles.Count+1),Output="udp://127.0.0.1:"+(5000+profiles.Count)};profiles.Add(p);Channels.Items.Add(p);Channels.SelectedItem=p;SaveData();}
 void Import_Click(object sender,RoutedEventArgs e){if(selected==null)return;var d=new OpenFileDialog{Multiselect=true,Filter="Video files|*.mp4;*.mkv;*.mov;*.avi;*.ts;*.mxf;*.webm|All files|*.*"};if(d.ShowDialog()==true){selected.Files.AddRange(d.FileNames);RefreshLists();SaveData();}}
 int SelectedIndex=>Playlist.SelectedIndex;
 void Remove_Click(object sender,RoutedEventArgs e){if(selected!=null&&SelectedIndex>=0){selected.Files.RemoveAt(SelectedIndex);RefreshLists();SaveData();}}
 void Up_Click(object sender,RoutedEventArgs e)=>Move(-1);
 void Down_Click(object sender,RoutedEventArgs e)=>Move(1);
 void Move(int delta){if(selected==null)return;var i=SelectedIndex;var j=i+delta;if(i<0||j<0||j>=selected.Files.Count)return;(selected.Files[i],selected.Files[j])=(selected.Files[j],selected.Files[i]);RefreshLists();Playlist.SelectedIndex=j;SaveData();}
 void Playlist_SelectionChanged(object sender,SelectionChangedEventArgs e) { }
 void Monitor_Failed(object sender,ExceptionRoutedEventArgs e){Diagnostic.Text="Video monitor: "+e.ErrorException.Message;}
 void Preview_Click(object sender,RoutedEventArgs e){var m=Playlist.SelectedItem as MediaItem;if(m==null)return;try{Preview.Stop();Preview.Source=new Uri(m.Path);Preview.Play();Diagnostic.Text="Previewing "+m.Name;}catch(Exception ex){Diagnostic.Text=ex.Message;}}
 void PreviewStop_Click(object sender,RoutedEventArgs e){Preview.Stop();}
 void Logo_Click(object sender,RoutedEventArgs e){var d=new OpenFileDialog{Filter="PNG logo|*.png|Images|*.png;*.jpg;*.jpeg"};if(d.ShowDialog()==true)LogoPath.Text=d.FileName;}
 void EventFile_Click(object sender,RoutedEventArgs e){var d=new OpenFileDialog{Filter="Media and images|*.mp4;*.mov;*.mkv;*.png;*.jpg;*.jpeg|All files|*.*"};if(d.ShowDialog()==true)EventValue.Text=d.FileName;}
 void AddEvent_Click(object sender,RoutedEventArgs e){
  if(selected==null)return;
  if(!TimeSpan.TryParseExact(EventTime.Text,"hh\\:mm",null,out _)){Diagnostic.Text="Use HH:MM, e.g. 18:30";return;}
  var type=(EventType.SelectedItem as ComboBoxItem)?.Content.ToString()??"Montage";
  if(string.IsNullOrWhiteSpace(EventValue.Text)){Diagnostic.Text="Select a file or enter text";return;}
  selected.Schedule.Add(new TimedEvent{Time=EventTime.Text,Type=type,Value=EventValue.Text.Trim()});RefreshLists();SaveData();
 }
 void RemoveEvent_Click(object sender,RoutedEventArgs e){if(selected!=null&&Events.SelectedItem is TimedEvent ev){selected.Schedule.Remove(ev);RefreshLists();SaveData();}}
 void Start_Click(object sender,RoutedEventArgs e){
  if(selected==null||running.ContainsKey(selected))return;
  ApplyFields();SaveData();
  if(!File.Exists(ffmpeg)){Diagnostic.Text="FFmpeg missing: "+ffmpeg;return;}
  if(selected.Files.Count==0){Diagnostic.Text="Import a video first";return;}
  var r=new ChannelRun();try{Launch(selected,r);running[selected]=r;UpdateStatus();}catch(Exception ex){Diagnostic.Text="Cannot start: "+ex.Message;}
 }
 void Stop_Click(object sender,RoutedEventArgs e){if(selected!=null&&running.Remove(selected,out var r)){StopProcess(r);Program.Stop();UpdateStatus();}}
 void Next_Click(object sender,RoutedEventArgs e){if(selected!=null&&running.TryGetValue(selected,out var r)){r.Skip=true;StopProcess(r);}}
 static void StopProcess(ChannelRun r){try{if(r.Process!=null&&!r.Process.HasExited)r.Process.Kill(entireProcessTree:true);}catch{}}
 void Timer_Tick(object? sender,EventArgs e){
  Clock.Text=DateTime.Now.ToString("HH:mm:ss");
  foreach(var (c,r) in running.ToArray()){
   try{
    if(r.Process==null||r.Process.HasExited){
     if(!r.Skip&&r.Process!=null&&r.Process.ExitCode!=0)throw new Exception("Encoder exited with code "+r.Process.ExitCode+". Check the log.");
     r.Skip=false; Launch(c,r);
    }
   }catch(Exception ex){Diagnostic.Text=c.Name+": "+ex.Message;StopProcess(r);running.Remove(c);}
  }
  UpdateStatus();
 }
 void UpdateStatus(){
  ChannelRun? r=null;
  var live=selected!=null&&running.TryGetValue(selected,out r);
  FooterStatus.Text=running.Count==0?"● OFF AIR":$"● {running.Count} CHANNEL(S) ON AIR";
  if(live&&r!=null){NowPlaying.Text=System.IO.Path.GetFileName(r.Clip);Elapsed.Text=(DateTime.Now-r.Started).ToString(@"hh\:mm\:ss");}
  else{NowPlaying.Text="OFF AIR";Elapsed.Text="00:00:00";}
 }
 static string EscapeFilter(string s)=>s.Replace("\\","/").Replace(":","\\:").Replace("'","\\'");
 void Launch(ChannelProfile c,ChannelRun r){
  var now=DateTime.Now;
  var due=c.Schedule.FirstOrDefault(ev=>string.CompareOrdinal(ev.Time,now.ToString("HH:mm"))<=0&&r.PlayedEvents.Add(now.ToString("yyyyMMdd")+"|"+ev.Time+"|"+ev.Type+"|"+ev.Value));
  var clip=due!=null&&due.Type is "Montage" or "Video advertisement"?due.Value:c.Files[r.Index++%c.Files.Count];
  if(!File.Exists(clip))throw new FileNotFoundException("Media missing",clip);
  var a=new List<string>{"-hide_banner","-nostdin","-loglevel","warning","-re","-i",clip};
  var filter="[0:v]scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2,setsar=1[v0]";
  var last="v0";var input=1;
  if(due?.Type=="L-shape image"&&File.Exists(due.Value)){a.AddRange(new[]{"-loop","1","-i",due.Value});filter+=";[v0]scale=960:540[small];[1:v]scale=1280:720[ad];[ad][small]overlay=320:0[v1]";last="v1";input++;}
  if(File.Exists(c.Logo)){a.AddRange(new[]{"-loop","1","-i",c.Logo});filter+=$";[{input}:v]scale=160:-1[logo];[{last}][logo]overlay=W-w-22:22[v2]";last="v2";}
  var ticker=due?.Type=="Scrolling text"?due.Value:c.Ticker;
  if(!string.IsNullOrWhiteSpace(ticker)){
   var textPath=Path.Combine(directory,"ticker-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(textPath,ticker);
   var font=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
   filter+=$";[{last}]drawbox=x=0:y=660:w=1280:h=60:color=black@0.7:t=fill,drawtext=fontfile='{EscapeFilter(font)}':textfile='{EscapeFilter(textPath)}':expansion=none:fontcolor=white:fontsize=30:x=w-mod(t*90\\,w+tw):y=674[v3]";last="v3";
  }
  a.AddRange(new[]{"-filter_complex",filter,"-map","["+last+"]","-map","0:a:0?","-c:v","libx264","-preset","veryfast","-pix_fmt","yuv420p","-c:a","aac","-b:a","128k","-shortest"});
  if(c.Output.StartsWith("rtmp",StringComparison.OrdinalIgnoreCase))a.AddRange(new[]{"-f","flv"});
  else if(c.Output.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase))a.AddRange(new[]{"-f","hls","-hls_time","4","-hls_flags","append_list+omit_endlist"});
  else if(c.Output.StartsWith("udp://")||c.Output.StartsWith("srt://"))a.AddRange(new[]{"-f","mpegts"});
  else throw new Exception("Output must be UDP, SRT, RTMP or an HLS .m3u8 file path");
  a.Add(c.Output);
  var start=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
  foreach(var arg in a)start.ArgumentList.Add(arg);
  var proc=new Process{StartInfo=start,EnableRaisingEvents=true};
  var log=Path.Combine(directory,"encoder-"+new string(c.Name.Where(char.IsLetterOrDigit).ToArray())+".log");
  proc.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)try{File.AppendAllText(log,e.Data+Environment.NewLine);}catch{}};
  if(!proc.Start())throw new Exception("FFmpeg did not start");proc.BeginErrorReadLine();
  r.Process=proc;r.Clip=clip;r.Started=DateTime.Now;
  if(c==selected){Program.Stop();Program.Source=new Uri(clip);Program.Play();}
 }
}