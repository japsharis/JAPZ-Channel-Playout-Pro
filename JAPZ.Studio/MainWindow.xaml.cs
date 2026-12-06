using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Globalization;
using Microsoft.Win32;

namespace JAPZ.Studio;

public class ChannelProfile {
 public List<ScrollAd> ScrollAds {get;set;}=new();
 public List<FolderProgramme> FolderSchedule {get;set;}=new();
 public List<SponsorEntry> Sponsors {get;set;}=new();
 public string WatermarkMode {get;set;}="Off";
 public string WatermarkValue {get;set;}="";
 public string WatermarkGeometry {get;set;}="480,300,180";
 public double WatermarkOpacity {get;set;}=0.3;
 public bool SmokeWarning {get;set;}
 public bool DrinkWarning {get;set;}
 public string SmokeWarningFile {get;set;}="";
 public string DrinkWarningFile {get;set;}="";
 public List<string> DefaultFiles {get;set;}=new();
 public bool DefaultPlaylistEnabled {get;set;}
 public bool ContinuousPlaylist {get;set;}
 public int OutputHeight {get;set;}=720;
 public string LowerThird {get;set;}=""; public string LowerThirdStyle {get;set;}="Classic"; public int LowerThirdSeconds {get;set;}=10; public bool LowerThirdAnimated {get;set;}=true;
 public int VideoKbps {get;set;}=4500; public int OutputFps {get;set;}=25;
 public bool AutoSignalFailover {get;set;}
 public int SignalFailoverSeconds {get;set;}=10;
 public bool AutoPrimaryRetry {get;set;}
 public int PrimaryRetrySeconds {get;set;}=60;
 public bool ArchiveEnabled {get;set;}
 public string Name {get;set;}="New Channel"; public string Encoder {get;set;}="CPU";
 public string Output {get;set;}="udp://127.0.0.1:5000";
 public string Logo {get;set;}="";
 public string Ticker {get;set;}="";
 public string SpecialTicker {get;set;}="";
 public bool ClockEnabled {get;set;}
 public string ClockFormat {get;set;}="HH:mm:ss";
 public string ClockGeometry {get;set;}="1040,620,30";
 public string SponsorLogo {get;set;}="";
 public string SponsorGeometry {get;set;}="20,620,150";
 public double SponsorOpacity {get;set;}=1;
 public bool VideoBorderEnabled {get;set;}
 public string VideoBorderStyle {get;set;}="Gold";
 public string Backup {get;set;}=""; public bool Loop {get;set;}=true; public double Volume {get;set;}=1; public string LGeometry {get;set;}="320,0,960,540"; public string LogoGeometry {get;set;}="1098,22,160"; public double LogoOpacity {get;set;}=1; public string TickerStyle {get;set;}="30,90"; public string TickerColors {get;set;}="white,black@0.7"; public bool Reverse {get;set;} public bool Mute {get;set;} public string Font {get;set;}="arial.ttf"; public List<string> Library {get;set;}=new();
 public List<string> Files {get;set;}=new();
 public List<TimedEvent> Schedule {get;set;}=new();
 public override string ToString()=>Name;
}
public class TimedEvent {
 public string Time {get;set;}="18:00";
 public string Type {get;set;}="Montage";
 public string Value {get;set;}=""; public List<string> CommercialFiles {get;set;}=new();
 public string Day {get;set;}="Daily"; public DateTime? Date {get;set;} public int Duration {get;set;} public int Repeat {get;set;}=1;
 public string Display=>$"{(Date.HasValue?Date.Value.ToString("yyyy-MM-dd"):Day)} {Time} | {Type} | {Duration}s x{Repeat} | {(CommercialFiles.Count>0?$"{CommercialFiles.Count} commercial clips":Value)}";
}
public partial class MainWindow : Window {
 readonly string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JAPZ Studio V6");
 readonly List<ChannelProfile> profiles=new();
 readonly Dictionary<ChannelProfile,ChannelRun> running=new();
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(250)};
 string ffmpeg="";
 bool loading=true; bool seeking; readonly Dictionary<string,TimeSpan> durations=new(); Window? programFull; Image? fullImage;
 ChannelProfile? selected;
 sealed class ChannelRun {
  public string LiveTickerPath="", LiveLowerPath="";
  public List<(string File,TimeSpan Duration)> BatchTimeline=new();
  public long EncodedMicroseconds=-1; public int BatchReportedIndex=-1;
  public DateTime? SignalFaultSince;
  public DateTime? AutomaticBackupSince;
  public volatile bool BlackSignal,FrozenSignal,SilentSignal;
  public Process? Process;
  public DateTime GraphicsEpoch=DateTime.UtcNow;
  public int Index; public int DefaultIndex; public FolderProgramme? FolderSlot; public int FolderIndex;
  public string Clip="";
  public DateTime Started;
  public string LastError="";
  public bool Skip; public string Frame=""; public bool Emergency; public bool BackupUsed; public TimedEvent? RepeatEvent; public int Repeats; public TimeSpan Duration; public double Left=-60,Right=-60; public Process? Display; public Process? Decoder; public TimedEvent? ActiveEvent,PendingEvent; public string ResumeClip=""; public TimeSpan ResumeOffset,ClipOffset; public bool Reapply;
  public HashSet<string> PlayedEvents=new();
 }
 public MainWindow(){
  InitializeComponent();
  OrganizeOperatorWorkspace();
  Title=Title.Replace("V5","V6",StringComparison.Ordinal);
  Directory.CreateDirectory(directory);
  ffmpeg=Path.Combine(AppContext.BaseDirectory,"bin","ffmpeg.exe");
  EngineStatus.Text=File.Exists(ffmpeg)?"FFmpeg bundled and ready":"FFmpeg is missing from the installer";
  try {var file=Path.Combine(directory,"channels.json");if(!File.Exists(file))file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JAPZ Studio V5","channels.json");if(!File.Exists(file))file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JAPZ Studio V4","channels.json");if(File.Exists(file))profiles.AddRange(JsonSerializer.Deserialize<List<ChannelProfile>>(File.ReadAllText(file))??new());} catch(Exception ex){Diagnostic.Text="Configuration error: "+ex.Message;}
  if(profiles.Count==0) profiles.Add(new ChannelProfile{Name="JAPZ TV HD"});
  foreach(var p in profiles) Channels.Items.Add(p);
  loading=false; Channels.SelectedIndex=0; EventType.SelectedIndex=0;
  Loaded+=(_,_)=>{if(!ShowEnterpriseLogin()){Close();return;}Title+=" | "+enterpriseUser!.Username+" ("+enterpriseUser.Role+")";loading=true;selected=null;Channels.Items.Clear();foreach(var p in profiles.Where(p=>enterpriseUser!.CanAccessChannel(p.Name)))Channels.Items.Add(p);loading=false;Channels.SelectedIndex=Channels.Items.Count>0?0:-1;timer.Tick+=Timer_Tick;timer.Start();EnableEnterpriseBackup();if(enterpriseUser!.Role=="Master")ResumeEnterpriseChannels();};
  Closing+=(_,_)=>{foreach(var r in running.Values) EndRun(r);};
 }
 bool CanOperateChannel(){if(selected!=null&&enterpriseUser?.CanAccessChannel(selected.Name)==true)return true;MessageBox.Show("Channel access denied.");return false;}
 bool CanConfigure(){if(selected!=null&&!CanOperateChannel())return false;if(enterpriseUser?.CanConfigure==true)return true;MessageBox.Show("Configuration access requires Master or Admin.");return false;}
 void LiveLowerThird_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 if(!running.TryGetValue(c,out var run)||run.Process==null||run.Process.HasExited||string.IsNullOrEmpty(run.LiveLowerPath)){Diagnostic.Text="Enable a lower third before live editing.";return;}
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
 var input=new System.Windows.Controls.TextBox{Text=c.LowerThird,MaxLength=120,Margin=new Thickness(0,0,0,12)};panel.Children.Add(input);
 var save=new Button{Content="UPDATE CAPTION"};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="Live lower-third caption",Width=480,SizeToContent=SizeToContent.Height,Content=panel};
 save.Click+=(_,_)=>{try{
 if(!running.TryGetValue(c,out var current)||current!=run||run.Process==null||run.Process.HasExited||string.IsNullOrEmpty(run.LiveLowerPath))throw new Exception("Lower third no longer active.");
 var temp=run.LiveLowerPath+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temp,input.Text);File.Move(temp,run.LiveLowerPath,true);c.LowerThird=input.Text;SaveData();Log(c.Name+" live lower-third updated");Diagnostic.Text="Caption updated; existing display duration is unchanged.";w.Close();
 }catch(Exception ex){MessageBox.Show(ex.Message);}};w.ShowDialog();
 }
 void ConfigureLowerThird_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(20)};
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Lower-third caption (empty disables overlay)"});
 var caption=new System.Windows.Controls.TextBox{Text=c.LowerThird,MaxLength=120,Margin=new Thickness(0,8,0,12)};panel.Children.Add(caption);
 var styles=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"Classic","News Red","Sports Blue","Gold Premium","Minimal"},SelectedItem=c.LowerThirdStyle,Margin=new Thickness(0,4,0,10)};panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Broadcast caption style"});panel.Children.Add(styles);
 var animated=new System.Windows.Controls.CheckBox{Content="Fade caption in and out",IsChecked=c.LowerThirdAnimated};panel.Children.Add(animated);
 var seconds=new System.Windows.Controls.TextBox{Text=c.LowerThirdSeconds.ToString(),Margin=new Thickness(0,6,0,12)};panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Display duration (seconds, 3–120)"});panel.Children.Add(seconds);
 var save=new System.Windows.Controls.Button{Content="SAVE LOWER THIRD"};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="JAPZ | Lower third",Width=460,Height=320,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 save.Click+=(_,_)=>{if(!int.TryParse(seconds.Text,out var duration)||duration<3||duration>120){MessageBox.Show("Enter 3–120 seconds.");return;}c.LowerThird=caption.Text;c.LowerThirdStyle=styles.SelectedItem as string??"Classic";c.LowerThirdSeconds=duration;c.LowerThirdAnimated=animated.IsChecked==true;SaveData();w.Close();};w.ShowDialog();
 }
 void ConfigureResolution_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(20)};
 var choice=new System.Windows.Controls.ComboBox{ItemsSource=new[]{720,1080,2160},SelectedItem=c.OutputHeight,Margin=new Thickness(0,8,0,12)};panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Output height (720 HD / 1080 Full HD / 2160 UHD)"});panel.Children.Add(choice);
 var save=new System.Windows.Controls.Button{Content="SAVE OUTPUT RESOLUTION"};panel.Children.Add(save);
 var dialog=new Window{Owner=this,Title="JAPZ | "+c.Name+" output resolution",Width=480,Height=200,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 save.Click+=(_,_)=>{if(choice.SelectedItem is int h){c.OutputHeight=h;SaveData();dialog.Close();MessageBox.Show("Resolution applies at next encoder launch.");}};dialog.ShowDialog();
 }
 void ConfigureFailoverDelay_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(20)};
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Sustained video fault delay (5–120 seconds)"});
 var input=new System.Windows.Controls.TextBox{Text=c.SignalFailoverSeconds.ToString(),Margin=new Thickness(0,12,0,12)};panel.Children.Add(input);
 var save=new System.Windows.Controls.Button{Content="SAVE DELAY"};panel.Children.Add(save);
 var dialog=new Window{Owner=this,Title="JAPZ | "+c.Name+" failover settings",Width=420,Height=190,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 save.Click+=(_,_)=>{if(!int.TryParse(input.Text,out var seconds)||seconds<5||seconds>120){MessageBox.Show("Enter 5 to 120 seconds.");return;}c.SignalFailoverSeconds=seconds;SaveData();dialog.Close();};dialog.ShowDialog();
 }
 void ToggleSignalFailover_Click(object sender,RoutedEventArgs e){if(!CanConfigure()||selected==null)return;selected.AutoSignalFailover=!selected.AutoSignalFailover;SaveData();MessageBox.Show("Automatic signal failover "+(selected.AutoSignalFailover?"enabled":"disabled")+" for "+selected.Name);}
 void ToggleArchive_Click(object sender,RoutedEventArgs e){if(!CanConfigure()||selected==null)return;selected.ArchiveEnabled=!selected.ArchiveEnabled;SaveData();MessageBox.Show("Archive "+(selected.ArchiveEnabled?"enabled":"disabled")+" for next encoder launch. Files: "+Path.Combine(directory,"Archive"));}
 void SaveData(){try {File.WriteAllText(Path.Combine(directory,"channels.json"),JsonSerializer.Serialize(profiles,new JsonSerializerOptions{WriteIndented=true}));}catch(Exception ex){Diagnostic.Text=ex.Message;}}
 void Channels_SelectionChanged(object sender,SelectionChangedEventArgs e){
  if(loading)return;
  if(selected!=null) ApplyFields();
  selected=Channels.SelectedItem as ChannelProfile;
  loading=true;
  Playlist.ItemsSource=null;Events.ItemsSource=null;
  if(selected!=null){ChannelName.Text=selected.Name;EncoderChoice.Text=selected.Encoder;OutputUrl.Text=selected.Output;LogoPath.Text=selected.Logo;TickerText.Text=selected.Ticker;SpecialTickerText.Text=selected.SpecialTicker;ClockEnabledInput.IsChecked=selected.ClockEnabled;ClockFormatInput.Text=selected.ClockFormat;ClockGeometryInput.Text=selected.ClockGeometry;SponsorPathInput.Text=selected.SponsorLogo;SponsorGeometryInput.Text=selected.SponsorGeometry;SponsorOpacityInput.Text=selected.SponsorOpacity.ToString(CultureInfo.InvariantCulture);BorderEnabledInput.IsChecked=selected.VideoBorderEnabled;BorderStyleInput.Text=selected.VideoBorderStyle;BackupPath.Text=selected.Backup;LoopPlaylist.IsChecked=selected.Loop;OutputVolume.Text=selected.Volume.ToString(CultureInfo.InvariantCulture);LogoGeometry.Text=selected.LogoGeometry;LGeometry.Text=selected.LGeometry;LogoOpacity.Text=selected.LogoOpacity.ToString(CultureInfo.InvariantCulture);TickerStyle.Text=selected.TickerStyle;TickerColors.Text=selected.TickerColors;TickerReverse.IsChecked=selected.Reverse;MuteOutput.IsChecked=selected.Mute;TickerFont.Text=selected.Font;RefreshLists();UpdateLogoSample();}
  loading=false;UpdateStatus();
 }
 void RefreshLists(){if(selected==null)return;Playlist.ItemsSource=null;var start=DateTime.Now;var rundown=new List<MediaItem>();foreach(var f in selected.Files){var item=new MediaItem(f,(IsNetworkInput(f)?TimeSpan.Zero:DurationOf(f))){Start=start};rundown.Add(item);start+=item.Duration;}Playlist.ItemsSource=rundown;Events.ItemsSource=null;Events.ItemsSource=selected.Schedule.ToList();RefreshLibrary();}
 record MediaItem(string Path,TimeSpan Duration){public string Name=>System.IO.Path.GetFileName(Path); public DateTime? Start {get;set;} public DateTime? EndEstimate=>Start.HasValue?Start.Value+Duration:null; public string Display=>Start.HasValue?$"{Start:HH:mm:ss}–{Start.Value+Duration:HH:mm:ss}  {Name} ({Duration:hh\\:mm\\:ss})":$"{Name}  {Duration:hh\\:mm\\:ss}"; public BitmapSource? Thumbnail {get;set;}}
 void ApplyFields(){if(selected==null||enterpriseUser?.CanConfigure!=true||!enterpriseUser.CanAccessChannel(selected.Name))return;if(enterpriseUser.Role=="Master")selected.Name=ChannelName.Text.Trim();selected.Encoder=EncoderChoice.Text;selected.Output=OutputUrl.Text.Trim();selected.Logo=LogoPath.Text.Trim();selected.Ticker=TickerText.Text;selected.SpecialTicker=SpecialTickerText.Text;selected.ClockEnabled=ClockEnabledInput.IsChecked==true;selected.ClockFormat=ClockFormatInput.Text;selected.ClockGeometry=ClockGeometryInput.Text;selected.SponsorLogo=SponsorPathInput.Text;selected.SponsorGeometry=SponsorGeometryInput.Text;selected.SponsorOpacity=Number(SponsorOpacityInput.Text,1,0,1);selected.VideoBorderEnabled=BorderEnabledInput.IsChecked==true;selected.VideoBorderStyle=BorderStyleInput.Text;selected.Backup=BackupPath.Text;selected.Loop=LoopPlaylist.IsChecked==true;selected.Volume=Number(OutputVolume.Text,1,0,1);selected.LogoGeometry=LogoGeometry.Text;selected.LGeometry=LGeometry.Text;selected.LogoOpacity=Number(LogoOpacity.Text,1,0,1);selected.TickerStyle=TickerStyle.Text;selected.TickerColors=TickerColors.Text;selected.Reverse=TickerReverse.IsChecked==true;selected.Mute=MuteOutput.IsChecked==true;selected.Font=Path.GetFileName(TickerFont.Text);}
 void GraphicsPresets_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new StackPanel{Margin=new Thickness(16)};
 var choice=new ComboBox{ItemsSource=new[]{"News Red","Sports Blue","Gold Premium","Cinema Minimal","Music Studio"},SelectedIndex=0,Margin=new Thickness(0,8,0,12)};
 panel.Children.Add(new TextBlock{Text="Choose a graphics style. Existing media, captions and output settings are retained.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(choice);
 var apply=new Button{Content="SAVE GRAPHICS PRESET"};panel.Children.Add(apply);
 var w=new Window{Owner=this,Title="JAPZ | Broadcast graphics presets",Width=460,SizeToContent=SizeToContent.Height,Content=panel};
 apply.Click+=(_,_)=>{
 var preset=choice.SelectedItem as string;
 var (geometry,opacity,style,colors,lower)=preset switch{
 "News Red"=>("1098,22,160","1","30,90","white,0xA5162B@0.95","News Red"),
 "Sports Blue"=>("22,22,180","1","32,120","white,0x153F79@0.95","Sports Blue"),
 "Gold Premium"=>("1098,22,160","0.9","30,70","black,0xD4AF37@0.95","Gold Premium"),
 "Cinema Minimal"=>("1098,22,140","0.65","24,55","white,black@0.35","Minimal"),
 _=>("22,22,160","0.85","32,100","white,black@0.7","Classic")};
 c.LogoGeometry=LogoGeometry.Text=geometry;c.LogoOpacity=double.Parse(opacity,CultureInfo.InvariantCulture);LogoOpacity.Text=opacity;c.TickerStyle=TickerStyle.Text=style;c.TickerColors=TickerColors.Text=colors;c.LowerThirdStyle=lower;
 SaveData();Log(c.Name+" graphics preset "+preset);Diagnostic.Text="Preset saved for next encoder launch. Use Save to reapply now (encoder restart).";w.Close();
 };w.ShowDialog();
 }
 void LiveGraphicsVisibility_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
 var w=new Window{Owner=this,Title="Live graphics text visibility",Width=460,SizeToContent=SizeToContent.Height,Content=panel};
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Hide or restore text on the current encoder. Background bars remain visible; caption timing is unchanged.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
 void Add(string title,bool lower,bool show){
 var b=new System.Windows.Controls.Button{Content=title,Margin=new Thickness(0,4,0,4)};panel.Children.Add(b);
 b.Click+=(_,_)=>{try{
 if(!running.TryGetValue(c,out var run)||run.Process==null||run.Process.HasExited)throw new Exception("Channel is not on air.");
 var path=lower?run.LiveLowerPath:run.LiveTickerPath;if(string.IsNullOrEmpty(path))throw new Exception("Requested graphics filter is not active.");
 var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temp,show?(lower?c.LowerThird:c.Ticker):" ");File.Move(temp,path,true);
 Log(c.Name+" "+title);Diagnostic.Text=title+" — text updated.";
 }catch(Exception ex){MessageBox.Show(ex.Message);}};
 }
 Add("HIDE TICKER TEXT",false,false);Add("RESTORE TICKER TEXT",false,true);Add("HIDE LOWER-THIRD TEXT",true,false);Add("RESTORE LOWER-THIRD TEXT",true,true);w.ShowDialog();
 }
 void LiveTicker_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;
 var c=selected;var value=TickerText.Text;
 if(!running.TryGetValue(c,out var run)||run.Process==null||run.Process.HasExited||string.IsNullOrEmpty(run.LiveTickerPath)){Diagnostic.Text="Live ticker requires an active normal ticker. Save settings to enable it first.";return;}
 if(string.IsNullOrWhiteSpace(value)){Diagnostic.Text="Enter ticker text; disabling the ticker requires settings reapply.";return;}
 try{var temp=run.LiveTickerPath+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temp,value);File.Move(temp,run.LiveTickerPath,true);c.Ticker=value;SaveData();Diagnostic.Text="Live ticker text updated without encoder restart.";Log(c.Name+" live ticker updated");}catch(Exception ex){Diagnostic.Text=ex.Message;}
 }
 void Save_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;if(selected==null)return;ApplyFields();SaveData();Channels.Items.Refresh();Diagnostic.Text="Channel settings saved.";if(running.TryGetValue(selected,out var run)&&run.ActiveEvent==null&&!run.Emergency){run.ResumeClip=run.Clip;run.ResumeOffset=run.ClipOffset+(DateTime.Now-run.Started);run.Reapply=true;run.Skip=true;StopProcess(run);Diagnostic.Text="Settings reapplied to current clip (encoder restarts).";}}
 void NewChannel_Click(object sender,RoutedEventArgs e){if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required to create channels.");return;}ApplyFields();var p=new ChannelProfile{Name="JAPZ Channel "+(profiles.Count+1),Output="udp://127.0.0.1:"+(5000+profiles.Count)};profiles.Add(p);Channels.Items.Add(p);Channels.SelectedItem=p;SaveData();}
 void Import_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;if(selected==null)return;var d=new OpenFileDialog{Multiselect=true,Filter="Video files|*.mp4;*.mkv;*.mov;*.avi;*.ts;*.mxf;*.webm|All files|*.*"};if(d.ShowDialog()==true){ImportFiles(d.FileNames);}}
 int SelectedIndex=>Playlist.SelectedIndex;
 void Remove_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;if(selected!=null&&SelectedIndex>=0){selected.Files.RemoveAt(SelectedIndex);RefreshLists();SaveData();}}
 void Up_Click(object sender,RoutedEventArgs e)=>Move(-1);
 void Down_Click(object sender,RoutedEventArgs e)=>Move(1);
 void Move(int delta){if(!CanConfigure())return;if(selected==null)return;var i=SelectedIndex;var j=i+delta;if(i<0||j<0||j>=selected.Files.Count)return;(selected.Files[i],selected.Files[j])=(selected.Files[j],selected.Files[i]);RefreshLists();Playlist.SelectedIndex=j;SaveData();}
 void Playlist_SelectionChanged(object sender,SelectionChangedEventArgs e){if(Playlist.SelectedItem!=null&&Library!=null)Library.SelectedIndex=-1;}
 void Monitor_Failed(object sender,ExceptionRoutedEventArgs e){Diagnostic.Text="Video monitor: "+e.ErrorException.Message;}
 void Preview_Click(object sender,RoutedEventArgs e){var m=Playlist.SelectedItem as MediaItem ?? Library.SelectedItem as MediaItem;if(m==null)return;try{Preview.Stop();Preview.Source=new Uri(m.Path);Preview.Play();Diagnostic.Text="Previewing "+m.Name;}catch(Exception ex){Diagnostic.Text=ex.Message;}}
 void PreviewStop_Click(object sender,RoutedEventArgs e){Preview.Stop();}
 void Logo_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;var d=new OpenFileDialog{Filter="Static or animated logo|*.png;*.jpg;*.jpeg;*.gif;*.mov;*.webm;*.mp4|All files|*.*"};if(d.ShowDialog()==true){LogoPath.Text=d.FileName;UpdateLogoSample();}}
 void EventFile_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;var d=new OpenFileDialog{Filter="Media and images|*.mp4;*.mov;*.mkv;*.png;*.jpg;*.jpeg|All files|*.*"};if(d.ShowDialog()==true)EventValue.Text=d.FileName;}
 bool EditCommercialOrder(List<string> files){
 var panel=new System.Windows.Controls.DockPanel{Margin=new Thickness(16)};
 var buttons=new System.Windows.Controls.StackPanel{Orientation=System.Windows.Controls.Orientation.Horizontal};
 System.Windows.Controls.DockPanel.SetDock(buttons,System.Windows.Controls.Dock.Bottom);panel.Children.Add(buttons);
 var list=new System.Windows.Controls.ListBox{ItemsSource=files};panel.Children.Add(list);
 var w=new Window{Owner=this,Title="JAPZ | Commercial sequence",Width=750,Height=420,Content=panel};
 void MoveAd(int delta){var i=list.SelectedIndex;var j=i+delta;if(i<0||j<0||j>=files.Count)return;(files[i],files[j])=(files[j],files[i]);list.Items.Refresh();list.SelectedIndex=j;}
 foreach(var item in new[]{("MOVE UP",-1),("MOVE DOWN",1),("REMOVE",0)}){var b=new Button{Content=item.Item1,Margin=new Thickness(4)};buttons.Children.Add(b);b.Click+=(_,_)=>{if(item.Item2!=0)MoveAd(item.Item2);else if(list.SelectedIndex>=0&&files.Count>1){files.RemoveAt(list.SelectedIndex);list.Items.Refresh();}};}
 var ok=new Button{Content="CONFIRM ORDER",Margin=new Thickness(4)};buttons.Children.Add(ok);ok.Click+=(_,_)=>w.DialogResult=true;
 return w.ShowDialog()==true;
 }
 void CommercialBreak_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;
 if(!TimeSpan.TryParseExact(EventTime.Text,"hh\\:mm",null,out _)){Diagnostic.Text="Set commercial break time in HH:MM first.";return;}
 var picker=new OpenFileDialog{Multiselect=true,Filter="Video advertisements|*.mp4;*.mov;*.mkv;*.avi;*.ts|All files|*.*"};
 if(picker.ShowDialog()!=true||picker.FileNames.Length==0)return;
 var files=picker.FileNames.ToList();
 if(!EditCommercialOrder(files))return;
 if(MessageBox.Show("Schedule "+files.Count+" advertisements in file selection order at "+EventTime.Text+"?","Commercial break",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 selected.Schedule.Add(new TimedEvent{Time=EventTime.Text,Type="Video advertisement",Value=files[0],CommercialFiles=files,Day=EventDay.Text.Trim(),Date=EventDate.SelectedDate,Duration=0,Repeat=files.Count});
 RefreshLists();SaveData();
 }
 void AddEvent_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;
  if(selected==null)return;
  if(!TimeSpan.TryParseExact(EventTime.Text,"hh\\:mm",null,out _)){Diagnostic.Text="Use HH:MM, e.g. 18:30";return;}
  var type=(EventType.SelectedItem as ComboBoxItem)?.Content.ToString()??"Montage";
  if(string.IsNullOrWhiteSpace(EventValue.Text)){Diagnostic.Text="Select a file or enter text";return;}
  selected.Schedule.Add(new TimedEvent{Time=EventTime.Text,Type=type,Value=EventValue.Text.Trim(),Day=EventDay.Text.Trim(),Date=EventDate.SelectedDate,Duration=(int)Number(EventDuration.Text,0,0,86400),Repeat=(int)Number(EventRepeat.Text,1,1,100)});RefreshLists();SaveData();
 }
 void RemoveEvent_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;if(selected!=null&&Events.SelectedItem is TimedEvent ev){selected.Schedule.Remove(ev);RefreshLists();SaveData();}}
 void Start_Click(object sender,RoutedEventArgs e){if(!CanOperateChannel())return;
  if(selected==null||running.ContainsKey(selected))return;
  ApplyFields();SaveData();
  if(!File.Exists(ffmpeg)){Diagnostic.Text="FFmpeg missing: "+ffmpeg;return;}
  if(selected.Files.Count==0&&(!selected.DefaultPlaylistEnabled||!selected.DefaultFiles.Any(File.Exists))&&CurrentFolder(selected,DateTime.Now)==null){Diagnostic.Text="Import a video first";return;}
  var r=new ChannelRun();try{Launch(selected,r);running[selected]=r;SaveEnterpriseActiveChannels();UpdateStatus();}catch(Exception ex){EndRun(r);Diagnostic.Text="Cannot start: "+ex.Message;}
 }
 void Stop_Click(object sender,RoutedEventArgs e){if(!CanOperateChannel())return;if(selected!=null&&running.Remove(selected,out var r)){RecordCommercialEnd(selected,r,"Operator stopped");EndRun(r);Log(selected.Name+" STOP");SaveEnterpriseActiveChannels();ProgramFrame.Source=null;UpdateStatus();}}
 void Next_Click(object sender,RoutedEventArgs e){if(!CanOperateChannel())return;if(selected!=null&&running.TryGetValue(selected,out var r)){r.PendingEvent=null;r.RepeatEvent=null;if(r.ActiveEvent?.Type is "L-shape image" or "L-shape video" or "Scrolling text")r.ResumeClip="";r.Skip=true;StopProcess(r);}}
 static void StopProcess(ChannelRun r){try{if(r.Process!=null&&!r.Process.HasExited)r.Process.Kill(entireProcessTree:true);}catch{}}
 readonly System.Collections.Generic.HashSet<string> backgroundIncidents=new();
 void RecordBackgroundIncidents(){
 try{
 var current=new System.Collections.Generic.HashSet<string>();
 foreach(var (c,r) in running){
 if(r.Process==null||r.Process.HasExited)continue;
 if(r.BlackSignal)current.Add(c.Name+":black");if(r.FrozenSignal)current.Add(c.Name+":freeze");if(r.SilentSignal)current.Add(c.Name+":silence");
 if((DateTime.Now-r.Started).TotalSeconds>=5&&(!File.Exists(r.Frame)||(DateTime.UtcNow-File.GetLastWriteTimeUtc(r.Frame)).TotalSeconds>=5))current.Add(c.Name+":stale");
 }
 var now=DateTime.UtcNow.ToString("O");var changes=current.Except(backgroundIncidents).Select(x=>now+"\tSTART\t"+x).Concat(backgroundIncidents.Except(current).Select(x=>now+"\tCLEAR\t"+x)).ToArray();
 if(changes.Length>0)File.AppendAllLines(Path.Combine(directory,"broadcast-incidents.tsv"),changes);
 backgroundIncidents.Clear();backgroundIncidents.UnionWith(current);
 }catch(Exception ex){Log("Incident history: "+ex.Message);}
 }
 void Timer_Tick(object? sender,EventArgs e){
  RecordBackgroundIncidents();
  foreach(var (channel,run) in running.ToArray()) RecordContinuousProgramme(channel,run);
  Clock.Text=DateTime.Now.ToString("HH:mm:ss");
  foreach(var (c,r) in running.ToArray()){
   try{
    // Change active daily folder at its boundary; timed advertisements and emergency playback retain priority.
    if(r.Process!=null&&!r.Process.HasExited&&!r.Skip&&!r.Emergency&&!r.AutomaticBackupSince.HasValue&&r.ActiveEvent==null&&r.PendingEvent==null&&!r.Reapply){
     var slot=CurrentFolder(c,DateTime.Now);
     if(!ReferenceEquals(slot,r.FolderSlot)){r.FolderSlot=slot;r.FolderIndex=0;r.ResumeClip="";r.ResumeOffset=TimeSpan.Zero;r.Skip=true;StopProcess(r);Log(c.Name+" programme folder changed to "+(slot?.Name??"normal playlist"));continue;}
    }
    var fault=c.AutoSignalFailover&&r.Process!=null&&!r.Process.HasExited&&(r.BlackSignal||r.FrozenSignal)&&File.Exists(c.Backup)&&!string.Equals(r.Clip,c.Backup,StringComparison.OrdinalIgnoreCase);
    if(!fault)r.SignalFaultSince=null;else {r.SignalFaultSince??=DateTime.UtcNow;if(DateTime.UtcNow-r.SignalFaultSince.Value>=TimeSpan.FromSeconds(Math.Clamp(c.SignalFailoverSeconds,5,120))){r.SignalFaultSince=null;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;r.Emergency=true;r.AutomaticBackupSince=DateTime.UtcNow;r.Skip=true;StopProcess(r);Log(c.Name+" automatic signal failover");continue;}}
    if(r.Process!=null&&!r.Process.HasExited&&r.ActiveEvent==null&&r.PendingEvent==null&&!r.Reapply&&!r.AutomaticBackupSince.HasValue){var now=DateTime.Now;var due=c.Schedule.FirstOrDefault(ev=>IsDue(ev,now)&&r.PlayedEvents.Add(EventKey(ev,now)));if(due!=null){r.ResumeClip=r.Clip;r.ResumeOffset=r.ClipOffset+(now-r.Started);r.PendingEvent=due;r.Skip=true;StopProcess(r);Log(c.Name+" scheduled interruption "+due.Type);}}
    if(r.AutomaticBackupSince.HasValue&&string.Equals(r.Clip,c.Backup,StringComparison.OrdinalIgnoreCase)&&r.Process!=null&&!r.Process.HasExited&&c.AutoPrimaryRetry&&(DateTime.UtcNow-r.AutomaticBackupSince.Value).TotalSeconds>=Math.Clamp(c.PrimaryRetrySeconds,30,600)){
     var candidates=Enumerable.Range(0,c.Files.Count).Select(i=>(Math.Max(0,r.Index)+i)%c.Files.Count).Where(i=>!string.Equals(c.Files[i],c.Backup,StringComparison.OrdinalIgnoreCase)&&!IsNetworkInput(c.Files[i])&&File.Exists(c.Files[i])).ToArray();
     if(candidates.Length>0){r.AutomaticBackupSince=null;r.Index=candidates[0];r.Emergency=false;r.BackupUsed=false;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;r.Skip=true;StopProcess(r);Log(c.Name+" automatic local primary retry");continue;}
     r.AutomaticBackupSince=DateTime.UtcNow;
    }
    if(r.Process==null||r.Process.HasExited){
     if(!r.Skip&&r.Process!=null&&r.Process.ExitCode==0&&r.AutomaticBackupSince.HasValue&&string.Equals(r.Clip,c.Backup,StringComparison.OrdinalIgnoreCase)&&File.Exists(c.Backup)){r.Emergency=true;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;Log(c.Name+" repeating automatic emergency backup");}
     if(r.BatchTimeline.Count>0){var outcome=r.Skip?"Interrupted":r.Process==null?"Unknown":r.Process.ExitCode==0?"Encoder batch completed":"Encoder failed";Log(c.Name+" continuous batch outcome: "+outcome);RecordBatchOutcome(c,"Continuous playlist batch",outcome,System.Threading.Interlocked.Read(ref r.EncodedMicroseconds));if(r.BatchReportedIndex>=0)Log(c.Name+" last observed programme: "+r.BatchTimeline[r.BatchReportedIndex].File);}
     RecordCommercialEnd(c,r,r.Skip?"Interrupted":r.Process==null?"Unknown":r.Process.ExitCode==0?"Encoder completed":"Encoder failed");
     if(r.ActiveEvent!=null&&(r.ActiveEvent.Type is "L-shape image" or "L-shape video" or "Scrolling text")&&!string.IsNullOrEmpty(r.ResumeClip)){r.ResumeOffset+=r.Duration;if(DurationOf(r.ResumeClip)>TimeSpan.Zero&&r.ResumeOffset>=DurationOf(r.ResumeClip))r.ResumeClip="";}
 if(!r.Skip&&r.Process!=null&&r.Process.ExitCode!=0){Log(c.Name+" encoder error "+r.Process.ExitCode);if(!r.BackupUsed&&File.Exists(c.Backup)&&!string.Equals(r.Clip,c.Backup,StringComparison.OrdinalIgnoreCase)){r.Emergency=true;r.BackupUsed=true;r.AutomaticBackupSince=DateTime.UtcNow;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;}else throw new Exception("Encoder failed; check logs");}else r.BackupUsed=false;
 if(!c.Loop&&r.Index>=c.Files.Count&&CurrentFolder(c,DateTime.Now)==null&&(!c.DefaultPlaylistEnabled||!c.DefaultFiles.Any(File.Exists))&&!r.Emergency&&r.RepeatEvent==null&&r.PendingEvent==null&&string.IsNullOrEmpty(r.ResumeClip)){EndRun(r);running.Remove(c);SaveEnterpriseActiveChannels();continue;}
 r.Process?.Dispose();StopDecoder(r);
     r.Skip=false; Launch(c,r);
    }
   }catch(Exception ex){Diagnostic.Text=c.Name+": "+ex.Message;Log(Diagnostic.Text);EndRun(r);running.Remove(c);SaveEnterpriseActiveChannels();}
  }
  if(Preview.NaturalDuration.HasTimeSpan){seeking=true;PreviewSeek.Maximum=Math.Max(1,Preview.NaturalDuration.TimeSpan.TotalSeconds);PreviewSeek.Value=Preview.Position.TotalSeconds;seeking=false;}
 UpdateStatus();
 }
 void RecordBatchOutcome(ChannelProfile channel,string file,string outcome,long us){
 try{var path=Path.Combine(directory,"programme-outcomes.csv");string Q(string v)=>"\""+v.Replace("\"","\"\"")+"\"";if(!File.Exists(path))File.AppendAllText(path,"UTC,Channel,Media,Outcome,EncoderMicroseconds"+Environment.NewLine);File.AppendAllText(path,string.Join(",",Q(DateTime.UtcNow.ToString("O")),Q(channel.Name),Q(file),Q(outcome),us.ToString(CultureInfo.InvariantCulture))+Environment.NewLine);}catch(Exception ex){Log("Programme outcome report: "+ex.Message);}
 }
 void RecordContinuousProgramme(ChannelProfile channel,ChannelRun run){
 if(run.BatchTimeline.Count==0)return;
 var us=System.Threading.Interlocked.Read(ref run.EncodedMicroseconds);if(us<0)return;
 var position=TimeSpan.FromTicks(Math.Min(us,long.MaxValue/10)*10);
 for(int i=0;i<run.BatchTimeline.Count;i++){
 var item=run.BatchTimeline[i];
 if(position<item.Duration){
 if(run.BatchReportedIndex!=i){
 if(run.BatchReportedIndex>=0&&run.BatchReportedIndex<i){Log(channel.Name+" continuous programme boundary passed: "+run.BatchTimeline[run.BatchReportedIndex].File);RecordBatchOutcome(channel,run.BatchTimeline[run.BatchReportedIndex].File,"Boundary passed",us);}
 for(int missed=run.BatchReportedIndex+1;missed<i;missed++){Log(channel.Name+" continuous programme boundary not observed: "+run.BatchTimeline[missed].File);RecordBatchOutcome(channel,run.BatchTimeline[missed].File,"Transition not observed",us);}
 try{RecordPlayback(channel,item.File,null,item.Duration);RecordBatchOutcome(channel,item.File,"Start observed",us);run.BatchReportedIndex=i;Log(channel.Name+" continuous programme observed at encoder us="+us+" : "+item.File);}catch(Exception ex){Log("Continuous reporting: "+ex.Message);}
 }
 break;
 }
 position-=item.Duration;
 }
 }
 void UpdateStatus(){
  ChannelRun? r=null;
  var live=selected!=null&&running.TryGetValue(selected,out r);
  FooterStatus.Text=running.Count==0?"● OFF AIR":$"● {running.Count} CHANNEL(S) ON AIR";
  if(live&&r!=null){NowPlaying.Text=(File.Exists(r.Frame)?"● ON AIR  ":"STARTING  ")+System.IO.Path.GetFileName(r.Clip);Elapsed.Text="Remaining "+(r.Duration-(DateTime.Now-r.Started)>TimeSpan.Zero?r.Duration-(DateTime.Now-r.Started):TimeSpan.Zero).ToString(@"hh\:mm\:ss");if(r.BatchTimeline.Count>0){var encoded=System.Threading.Interlocked.Read(ref r.EncodedMicroseconds);var elapsed=encoded>=0?TimeSpan.FromTicks(Math.Min(encoded,long.MaxValue/10)*10):TimeSpan.Zero;foreach(var item in r.BatchTimeline){if(elapsed<item.Duration){NowPlaying.Text="● CONTINUOUS | "+Path.GetFileName(item.File);Elapsed.Text="Encoder-based remaining "+(item.Duration-elapsed).ToString(@"hh\:mm\:ss");break;}elapsed-=item.Duration;}}ReadFrame(r);LeftMeter.Value=Math.Clamp(r.Left,-60,0);RightMeter.Value=Math.Clamp(r.Right,-60,0);}
  else{ProgramFrame.Source=null;LeftMeter.Value=-60;RightMeter.Value=-60;if(fullImage!=null)fullImage.Source=null;NowPlaying.Text="OFF AIR";Elapsed.Text="00:00:00";}
 }
 static string EscapeFilter(string s)=>s.Replace("\\","/").Replace(":","\\:").Replace("'","\\'");
 string NextProgramme(ChannelProfile c,ChannelRun r){
  var folder=CurrentFolder(c,DateTime.Now);
  if(!ReferenceEquals(folder,r.FolderSlot)){r.FolderSlot=folder;r.FolderIndex=0;}
  if(folder!=null){var files=folder.Files.Where(File.Exists).ToArray();if(files.Length>0)return files[(r.FolderIndex++ & int.MaxValue)%files.Length];}
  if(r.Index<c.Files.Count)return c.Files[r.Index++];
  if(c.DefaultPlaylistEnabled){var fallback=c.DefaultFiles.Where(File.Exists).ToList();if(fallback.Count>0)return fallback[(r.DefaultIndex++ & int.MaxValue)%fallback.Count];}
  if(c.Files.Count>0){r.Index=c.Loop?0:r.Index;return c.Files[r.Index++%c.Files.Count];}
  throw new InvalidOperationException("No playable programme or default playlist.");
 }
 void Launch(ChannelProfile c,ChannelRun r){
  var now=DateTime.Now;
  var due=r.Reapply||r.Emergency?null:r.PendingEvent??r.RepeatEvent??(string.IsNullOrEmpty(r.ResumeClip)?c.Schedule.FirstOrDefault(ev=>IsDue(ev,now)&&r.PlayedEvents.Add(EventKey(ev,now))):null);r.PendingEvent=null;r.ActiveEvent=due;
  if(due!=null){if(r.RepeatEvent==null){r.Repeats=Math.Max(1,due.Repeat);r.RepeatEvent=due;}if(--r.Repeats<=0)r.RepeatEvent=null;}
 var offset=TimeSpan.Zero; string clip;if(r.Emergency){clip=c.Backup;r.Emergency=false;r.ResumeClip="";r.Reapply=false;}else if(due!=null&&due.Type is "Montage" or "Video advertisement"){clip=due.CommercialFiles.Count>0?due.CommercialFiles[(Math.Max(1,due.Repeat)-1-r.Repeats)%due.CommercialFiles.Count]:due.Value;}else if(due!=null){if(!string.IsNullOrEmpty(r.ResumeClip)){clip=r.ResumeClip;offset=r.ResumeOffset;}else{clip=NextProgramme(c,r);r.ResumeClip=clip;r.ResumeOffset=TimeSpan.Zero;}}else if(!string.IsNullOrEmpty(r.ResumeClip)){clip=r.ResumeClip;offset=r.ResumeOffset;r.ResumeClip="";r.Reapply=false;if(DurationOf(clip)>TimeSpan.Zero&&offset>=DurationOf(clip)){offset=TimeSpan.Zero;clip=NextProgramme(c,r);}}else {clip=NextProgramme(c,r);}r.ClipOffset=offset;
  if(!IsNetworkInput(clip)&&!File.Exists(clip)&&File.Exists(c.Backup))clip=c.Backup;
  if(!IsNetworkInput(clip)&&!File.Exists(clip))throw new FileNotFoundException("Media missing",clip);
  var continuousBackup=r.AutomaticBackupSince.HasValue&&string.Equals(clip,c.Backup,StringComparison.OrdinalIgnoreCase)&&File.Exists(clip)&&!IsNetworkInput(clip);r.BatchTimeline.Clear();r.EncodedMicroseconds=-1;r.BatchReportedIndex=-1;var batch=c.ContinuousPlaylist&&!c.DefaultPlaylistEnabled&&c.FolderSchedule.Count==0&&due==null&&!continuousBackup&&!r.BackupUsed&&r.AutomaticBackupSince==null&&offset==TimeSpan.Zero&&c.Schedule.Count==0&&c.Files.Count>1&&c.Files.All(f=>File.Exists(f)&&Path.GetExtension(f).Equals(".mp4",StringComparison.OrdinalIgnoreCase)&&Path.GetDirectoryName(f)==Path.Combine(directory,"NormalizedMedia")&&!f.Contains("'")&&!f.Contains("\r")&&!f.Contains("\n"))&&clip==c.Files[0]&&clip!=c.Backup;
 var a=new List<string>{"-hide_banner","-nostdin","-loglevel","info","-filter_complex_threads","1","-progress","pipe:2","-stats_period","0.5","-nostats"};if(!IsNetworkInput(clip))a.Add("-re");if(continuousBackup)a.AddRange(new[]{"-stream_loop","-1"});if(offset>TimeSpan.Zero&&!IsNetworkInput(clip))a.AddRange(new[]{"-ss",offset.TotalSeconds.ToString(CultureInfo.InvariantCulture)});if(IsNetworkInput(clip)&&Uri.TryCreate(clip,UriKind.Absolute,out var liveUri)&&liveUri.Scheme is "http" or "https")a.AddRange(new[]{"-reconnect","1","-reconnect_streamed","1","-reconnect_on_network_error","1","-reconnect_on_http_error","429,5xx","-reconnect_delay_max","10","-rw_timeout","15000000"});if(IsCaptureInput(clip))a.AddRange(new[]{"-f","dshow","-rtbufsize","256M","-i",clip.Substring(6)});else if(batch){foreach(var f in c.Files){var d=DurationOf(f);if(d<=TimeSpan.Zero){r.BatchTimeline.Clear();break;}r.BatchTimeline.Add((f,d));}var manifest=Path.Combine(directory,"playlist-"+Guid.NewGuid().ToString("N")+".ffconcat");File.WriteAllLines(manifest,new[]{"ffconcat version 1.0"}.Concat(c.Files.Select(f=>"file '"+f.Replace("\\","/")+"'")));a.AddRange(new[]{"-f","concat","-safe","0","-i",manifest});r.Index=c.Files.Count;}else a.AddRange(new[]{"-i",clip});
  var height=c.OutputHeight is 1080 or 2160?c.OutputHeight:720;var width=height*16/9;int G(int v)=> (int)Math.Round(v*height/720.0);int E(int v)=>Math.Max(2,G(v)/2*2);var filter=$"[0:v]scale={width}:{height}:force_original_aspect_ratio=decrease,pad={width}:{height}:(ow-iw)/2:(oh-ih)/2,setsar=1[v0]";
  var last="v0";var input=1;
  if((due?.Type=="L-shape image"||due?.Type=="L-shape video")&&File.Exists(due.Value)){a.AddRange(due.Type=="L-shape image"?new[]{"-loop","1","-i",due.Value}:new[]{"-stream_loop","-1","-i",due.Value});var g=Ints(c.LGeometry,new[]{320,0,960,540},0,1280);filter+=$";[v0]scale={E(g[2])}:{E(g[3])}[small];[1:v]scale={width}:{height}[ad];[ad][small]overlay={G(g[0])}:{G(g[1])}:shortest=1[v1]";last="v1";input++;}
  if(File.Exists(c.Logo)){var animated=new[]{".gif",".mov",".webm",".mp4"}.Contains(Path.GetExtension(c.Logo).ToLowerInvariant());a.AddRange(animated?new[]{"-stream_loop","-1","-i",c.Logo}:new[]{"-loop","1","-i",c.Logo});var geometry=Ints(c.LogoGeometry,new[]{1098,22,160},0,1280);filter+=$";[{input}:v]scale={E(geometry[2])}:-1,format=rgba,colorchannelmixer=aa={c.LogoOpacity.ToString(CultureInfo.InvariantCulture)}[logo];[{last}][logo]overlay={G(geometry[0])}:{G(geometry[1])}:shortest=1[v2]";last="v2";input++;}
  r.LiveTickerPath="";
  var ticker=due?.Type=="Scrolling text"?due.Value:c.ScrollAds.Any(x=>x.Enabled&&!string.IsNullOrWhiteSpace(x.Message))?"":c.Ticker;
  if(!string.IsNullOrWhiteSpace(ticker)){
   var textPath=Path.Combine(directory,"ticker-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(textPath,ticker);if(due?.Type!="Scrolling text")r.LiveTickerPath=textPath;
   var font=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),Path.GetFileName(c.Font));if(!File.Exists(font))font=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
   var style=Ints(c.TickerStyle,new[]{30,90},1,500);var colors=c.TickerColors.Split(',');var fc=ColorValue(colors.ElementAtOrDefault(0),"white");var bg=ColorValue(colors.ElementAtOrDefault(1),"black@0.7");var motion=c.Reverse?$"mod(t*{G(style[1])}\\,w+tw)-tw":$"w-mod(t*{G(style[1])}\\,w+tw)";filter+=$";[{last}]drawbox=x=0:y={G(660)}:w={width}:h={G(60)}:color={bg}:t=fill,drawtext=fontfile='{EscapeFilter(font)}':textfile='{EscapeFilter(textPath)}':reload=1:expansion=none:fontcolor={fc}:fontsize={G(style[0])}:x={motion}:y={G(674)}[v3]";last="v3";
  }
  if(!string.IsNullOrWhiteSpace(c.SpecialTicker)){
   var specialPath=Path.Combine(directory,"special-scroll-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(specialPath,c.SpecialTicker);
   var specialFont=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),Path.GetFileName(c.Font));if(!File.Exists(specialFont))specialFont=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
   var style=Ints(c.TickerStyle,new[]{30,90},1,500);var colors=c.TickerColors.Split(',');var fc=ColorValue(colors.ElementAtOrDefault(0),"white");var bg=ColorValue(colors.ElementAtOrDefault(1),"black@0.7");var motion=c.Reverse?$"mod(t*{G(style[1])}\\,w+tw)-tw":$"w-mod(t*{G(style[1])}\\,w+tw)";
   filter+=$";[{last}]drawbox=x=0:y={G(40)}:w={width}:h={G(55)}:color={bg}:t=fill,drawtext=fontfile='{EscapeFilter(specialFont)}':textfile='{EscapeFilter(specialPath)}':reload=1:expansion=none:fontcolor={fc}:fontsize={G(style[0])}:x={motion}:y={G(50)}[special]";last="special";
  }
  if(due?.Type!="Scrolling text"){
   var scrolls=c.ScrollAds.Where(x=>x.Enabled&&!string.IsNullOrWhiteSpace(x.Message)).Take(12).ToArray();
   // Estimate text width in the same Arial typeface; each ad has its own timed pass and banner.
   int ScrollSeconds(ScrollAd item){
    var fontSize=Math.Clamp(item.FontSize,12,70);var speed=Math.Clamp(item.Speed,25,400);
    var measured=new System.Windows.Media.FormattedText(item.Message,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new System.Windows.Media.Typeface("Arial"),fontSize,System.Windows.Media.Brushes.White,1.0);
    return Math.Max(1,(int)Math.Ceiling((1280+measured.WidthIncludingTrailingWhitespace)/speed));
   }
   var lengths=scrolls.Select(ScrollSeconds).ToArray();var scrollCycle=lengths.Sum();var scrollStart=0;
   var scrollPhase=scrollCycle>0?(long)(DateTime.UtcNow-r.GraphicsEpoch).TotalSeconds%scrollCycle:0;
   var scrollFont=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
   for(int j=0;j<scrolls.Length;j++){
    var item=scrolls[j];var end=scrollStart+lengths[j];var window=$"gte(mod(t+{scrollPhase},{scrollCycle}),{scrollStart})*lt(mod(t+{scrollPhase},{scrollCycle}),{end})";
    var textHeight=Math.Clamp(item.FontSize+18,30,90);var bannerHeight=Math.Clamp(item.ImageHeight,10,220);
    if(File.Exists(item.Image)){
     a.AddRange(new[]{"-loop","1","-i",item.Image});var layer="scrollimg"+j;var outLayer="scrollbanner"+j;
     filter+=$";[{input}:v]scale={width}:{E(bannerHeight)}[{layer}];[{last}][{layer}]overlay=0:{G(720-textHeight-bannerHeight)}:shortest=1:enable='{window}'[{outLayer}]";last=outLayer;input++;
    }
    var scrollPath=Path.Combine(directory,"scrollad-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(scrollPath,item.Message);
    var textLayer="scrolltext"+j;
    filter+=$";[{last}]drawbox=x=0:y={G(720-textHeight)}:w={width}:h={G(textHeight)}:color=black@0.85:t=fill:enable='{window}',drawtext=fontfile='{EscapeFilter(scrollFont)}':textfile='{EscapeFilter(scrollPath)}':expansion=none:fontcolor=white:fontsize={G(Math.Clamp(item.FontSize,12,70))}:x='w-(mod(t+{scrollPhase},{scrollCycle})-{scrollStart})*{G(Math.Clamp(item.Speed,25,400))}':y={G(720-textHeight+6)}:enable='{window}'[{textLayer}]";last=textLayer;scrollStart=end;
   }
  }
  if(c.ClockEnabled){var p=Ints(c.ClockGeometry,new[]{1040,620,30},0,1280);var format=c.ClockFormat=="hh:mm:ss tt"?"%I:%M:%S %p":c.ClockFormat=="HH:mm"?"%H:%M": "%H:%M:%S";var clock=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");filter+=$";[{last}]drawtext=fontfile='{EscapeFilter(clock)}':text='%{{localtime\\:{format}}}':expansion=normal:fontcolor=white:fontsize={G(Math.Clamp(p[2],12,96))}:box=1:boxcolor=black@0.55:boxborderw=8:x={G(p[0])}:y={G(p[1])}[clock]";last="clock";}
  if(File.Exists(c.SponsorLogo)){a.AddRange(new[]{"-loop","1","-i",c.SponsorLogo});var p=Ints(c.SponsorGeometry,new[]{20,620,150},0,1280);filter+=$";[{input}:v]scale={E(p[2])}:-1,format=rgba,colorchannelmixer=aa={c.SponsorOpacity.ToString(CultureInfo.InvariantCulture)}[sponsor];[{last}][sponsor]overlay={G(p[0])}:{G(p[1])}:shortest=1[sponsorout]";last="sponsorout";input++;}
  // Rotate enabled sponsor assets in sequence using the wall-clock phase at encoder start.
  var sponsors=c.Sponsors.Where(x=>x.Enabled&&File.Exists(x.File)).Take(24).ToArray();
  var cycle=sponsors.Sum(x=>Math.Clamp(x.Seconds,1,3600));var sponsorStart=0;
  var phase=cycle>0?(long)(DateTime.UtcNow-r.GraphicsEpoch).TotalSeconds%cycle:0;
  for(int si=0;si<sponsors.Length;si++){
   var item=sponsors[si];var end=sponsorStart+Math.Clamp(item.Seconds,1,3600);
   var p=Ints(c.SponsorGeometry,new[]{20,620,150},0,1280);var layer="spimg"+si;var output="spout"+si;
   a.AddRange(new[]{"-loop","1","-i",item.File});
   filter+=$";[{input}:v]scale={E(Math.Clamp(p[2],20,600))}:-1,format=rgba,colorchannelmixer=aa={Math.Clamp(c.SponsorOpacity,0,1).ToString(CultureInfo.InvariantCulture)}[{layer}];[{last}][{layer}]overlay={G(p[0])}:{G(p[1])}:shortest=1:enable='gte(mod(t+{phase},{cycle}),{sponsorStart})*lt(mod(t+{phase},{cycle}),{end})'[{output}]";
   last=output;input++;sponsorStart=end;
  }
  if(c.WatermarkMode=="Image"&&File.Exists(c.WatermarkValue)){
   var p=Ints(c.WatermarkGeometry,new[]{480,300,180},0,1280);
   a.AddRange(new[]{"-loop","1","-i",c.WatermarkValue});
   filter+=$";[{input}:v]scale={E(Math.Clamp(p[2],10,1280))}:-1,format=rgba,colorchannelmixer=aa={Math.Clamp(c.WatermarkOpacity,0,1).ToString(CultureInfo.InvariantCulture)}[wmimage];[{last}][wmimage]overlay={G(p[0])}:{G(p[1])}:shortest=1[wmout]";last="wmout";input++;
  }else if(c.WatermarkMode=="Text"&&!string.IsNullOrWhiteSpace(c.WatermarkValue)){
   var p=Ints(c.WatermarkGeometry,new[]{480,300,36},0,1280);var wm=Path.Combine(directory,"watermark-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(wm,c.WatermarkValue);var font=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
   filter+=$";[{last}]drawtext=fontfile='{EscapeFilter(font)}':textfile='{EscapeFilter(wm)}':expansion=none:fontcolor=white@{Math.Clamp(c.WatermarkOpacity,0,1).ToString(CultureInfo.InvariantCulture)}:fontsize={G(Math.Clamp(p[2],12,200))}:x={G(p[0])}:y={G(p[1])}[wmtext]";last="wmtext";
  }
  foreach(var warning in new[]{(c.SmokeWarning,c.SmokeWarningFile,"smoke",20),(c.DrinkWarning,c.DrinkWarningFile,"drink",250)}){
   if(!warning.Item1||!File.Exists(warning.Item2))continue;
   a.AddRange(new[]{"-loop","1","-i",warning.Item2});var n=warning.Item3;
   filter+=$";[{input}:v]scale={E(220)}:-1[warn{n}];[{last}][warn{n}]overlay={G(warning.Item4)}:H-h-{G(75)}:shortest=1[warnout{n}]";last="warnout"+n;input++;
  }
  if(c.VideoBorderEnabled){var color=c.VideoBorderStyle switch{"News Red"=>"0xC92A43","Sports Blue"=>"0x1976D2","White"=>"white",_=>"0xD4AF37"};filter+=$";[{last}]drawbox=x=0:y=0:w={width}:h={height}:color={color}:t={G(8)}[border]";last="border";}
  r.LiveLowerPath="";
  if(!string.IsNullOrWhiteSpace(c.LowerThird)){
 var lowerPath=Path.Combine(directory,"lower-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(lowerPath,c.LowerThird);
 var lowerFont=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf");
 var seconds=Math.Clamp(c.LowerThirdSeconds,3,120);var alpha=c.LowerThirdAnimated?$":alpha=\'max(0,min(1,min(t,{seconds}-t)))\'":"";
 var (lowerBg,lowerFg,lowerAccent)=c.LowerThirdStyle switch{"News Red"=>("0xA5162B@0.95","white","white"),"Sports Blue"=>("0x153F79@0.95","white","0x41C7FF"),"Gold Premium"=>("0xD4AF37@0.95","black","black"),"Minimal"=>("black@0.35","white","white"),_=>("black@0.75","white","0xD4AF37")};
 if(File.Exists(lowerFont)){r.LiveLowerPath=lowerPath;filter+=$";[{last}]drawbox=x={G(30)}:y={G(535)}:w={G(850)}:h={G(90)}:color={lowerBg}:t=fill:enable=\'lt(t,{seconds})\',drawbox=x={G(30)}:y={G(535)}:w={G(8)}:h={G(90)}:color={lowerAccent}:t=fill:enable=\'lt(t,{seconds})\',drawtext=fontfile='{EscapeFilter(lowerFont)}':textfile='{EscapeFilter(lowerPath)}':reload=1:expansion=none:fontcolor={lowerFg}:fontsize={G(38)}:x={G(50)}:y={G(555)}:enable=\'lt(t,{seconds})\'{alpha}[lower]";last="lower";}
 }
 filter+=$";[{last}]setsar=1[output]";
  a.AddRange(new[]{"-filter_complex",filter,"-map","[output]","-map","0:a:0?","-pix_fmt","yuv420p","-flags","+global_header","-r",Math.Clamp(c.OutputFps,24,60).ToString(),"-g",(Math.Clamp(c.OutputFps,24,60)*2).ToString(),"-c:a","aac","-b:a","128k","-af","volume="+(c.Mute?0:c.Volume).ToString(CultureInfo.InvariantCulture)+",silencedetect=n=-50dB:d=5,astats=metadata=1:reset=1,ametadata=print:key=lavfi.astats.1.RMS_level,ametadata=print:key=lavfi.astats.2.RMS_level"});
  a.AddRange(EncoderArguments(c));
  var destination=c.Output;if(destination.StartsWith("hdmi://local",StringComparison.OrdinalIgnoreCase)){var port=6400+profiles.IndexOf(c);destination="udp://127.0.0.1:"+port;var player=Path.Combine(AppContext.BaseDirectory,"bin","ffplay.exe");if(!File.Exists(player))throw new Exception("FFplay is missing");if(r.Display==null||r.Display.HasExited){var ps=new ProcessStartInfo(player){UseShellExecute=false};var displayArgs=new List<string>{"-fs","-noborder","-window_title",c.Name+" HDMI output"};if(Uri.TryCreate(c.Output,UriKind.Absolute,out var displayUri)){var xy=displayUri.AbsolutePath.Trim('/').Split(',');if(xy.Length==2&&int.TryParse(xy[0],out var x)&&int.TryParse(xy[1],out var y))displayArgs.AddRange(new[]{"-left",x.ToString(CultureInfo.InvariantCulture),"-top",y.ToString(CultureInfo.InvariantCulture)});}displayArgs.Add("udp://127.0.0.1:"+port+"?fifo_size=1000000&overrun_nonfatal=1");foreach(var arg in displayArgs)ps.ArgumentList.Add(arg);r.Display=Process.Start(ps);}}
  string mux;if(destination.StartsWith("rtmp",StringComparison.OrdinalIgnoreCase))mux="f=flv";
  else if(destination.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase))mux="f=hls:hls_time=4:hls_flags=append_list+omit_endlist";
  else if(destination.StartsWith("udp://")||destination.StartsWith("srt://"))mux="f=mpegts";
  else throw new Exception("Output must be UDP, SRT, RTMP or an HLS .m3u8 file path");
  var duration=IsNetworkInput(clip)?TimeSpan.Zero:DurationOf(clip)-offset;if(duration<TimeSpan.Zero)duration=TimeSpan.Zero;if(due!=null&&due.Duration>0)duration=duration>TimeSpan.Zero?TimeSpan.FromSeconds(Math.Min(duration.TotalSeconds,due.Duration)):TimeSpan.FromSeconds(due.Duration);if(continuousBackup||batch)duration=TimeSpan.Zero;if(duration>TimeSpan.Zero)a.AddRange(new[]{"-t",duration.TotalSeconds.ToString(CultureInfo.InvariantCulture)});
  if(File.Exists(r.Frame))try{File.Delete(r.Frame);}catch{} r.Frame=Path.Combine(directory,"frame-"+Guid.NewGuid().ToString("N")+".jpg");var monitorPort=6500+profiles.IndexOf(c);StartDecoder(r,monitorPort);var archive="";if(c.ArchiveEnabled){var folder=Path.Combine(directory,"Archive");Directory.CreateDirectory(folder);var file=Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")+".ts");archive="|[f=mpegts:onfail=ignore]"+EscapeTee(file);}a.AddRange(new[]{"-f","tee","-use_fifo","1","["+mux+"]"+EscapeTee(destination)+"|[f=mpegts:onfail=ignore]udp://127.0.0.1:"+monitorPort+"?pkt_size=1316"+archive});
  var start=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
  foreach(var arg in a)start.ArgumentList.Add(arg);
  var proc=new Process{StartInfo=start,EnableRaisingEvents=true};
  var log=Path.Combine(directory,"encoder-"+new string(c.Name.Where(char.IsLetterOrDigit).ToArray())+".log");
  proc.ErrorDataReceived+=(_,e)=>{if(e.Data==null)return;var line=e.Data;if(line.StartsWith("out_time_us=")){if(long.TryParse(line.Substring(12),out var us)&&us>=0)System.Threading.Interlocked.Exchange(ref r.EncodedMicroseconds,us);return;}if(line.Contains("silence_start:"))r.SilentSignal=true;if(line.Contains("silence_end:"))r.SilentSignal=false;foreach(var channel in new[]{1,2}){var key=$"lavfi.astats.{channel}.RMS_level=";var pos=line.IndexOf(key,StringComparison.Ordinal);if(pos>=0){var value=line[(pos+key.Length)..].Trim();var level=double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var parsed)&&double.IsFinite(parsed)?parsed:-60;if(channel==1)r.Left=level;else r.Right=level;return;}}if(!line.Contains("Parsed_ametadata")&&!line.StartsWith("frame="))try{File.AppendAllText(log,line+Environment.NewLine);}catch{}};
  try{if(!proc.Start())throw new Exception("FFmpeg did not start");proc.BeginErrorReadLine();}catch{StopDecoder(r);throw;}
  r.Process=proc;r.Clip=batch?"Continuous playlist batch":clip;r.Started=DateTime.Now;
  r.Duration=duration;RecordPlayback(c,clip,due,duration);Log(c.Name+" PLAY "+clip+(due==null?"":" EVENT "+due.Type));
 }

 static double Number(string s,double fallback,double min,double max)=>double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&double.IsFinite(n)?Math.Clamp(n,min,max):fallback;
 static int[] Ints(string s,int[] defaults,int min,int max){var parts=s.Split(',');return defaults.Select((v,i)=>(int)Number(parts.ElementAtOrDefault(i)??"",v,min,max)).ToArray();}
 static string ColorValue(string? s,string fallback)=>s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,@"^[a-zA-Z0-9]+(@[01](\.[0-9]+)?)?$")?s:fallback;
 void Log(string s){try{File.AppendAllText(Path.Combine(directory,"activity.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" "+s+Environment.NewLine);}catch{}}
 TimeSpan DurationOf(string p){
 if(IsNetworkInput(p))return TimeSpan.Zero;
  if(durations.TryGetValue(p,out var d))return d;
  try{var probe=Path.Combine(AppContext.BaseDirectory,"bin","ffprobe.exe");if(!File.Exists(probe))return TimeSpan.Zero;
   var s=new ProcessStartInfo(probe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
   foreach(var arg in new[]{"-v","error","-show_entries","format=duration","-of","default=noprint_wrappers=1:nokey=1",p})s.ArgumentList.Add(arg);
   using var proc=Process.Start(s)!;if(!proc.WaitForExit(3000)){proc.Kill();return TimeSpan.Zero;}
   if(double.TryParse(proc.StandardOutput.ReadToEnd().Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out var sec)&&sec>=0&&sec<8640000) d=TimeSpan.FromSeconds(sec);
  }catch{} durations[p]=d;return d;
 }
 void RefreshLibrary(){if(selected==null||Library==null)return;var items=selected.Library.Concat(selected.Files).Distinct(StringComparer.OrdinalIgnoreCase).Where(p=>Path.GetFileName(p).Contains(LibrarySearch?.Text??"",StringComparison.OrdinalIgnoreCase)).Select(p=>new MediaItem(p,DurationOf(p))).ToList();Library.ItemsSource=items;_ = LoadThumbnails(items);}
 void ImportFiles(IEnumerable<string> files){if(selected==null||!CanConfigure())return;foreach(var f in files.Where(File.Exists)){if(!selected.Library.Contains(f))selected.Library.Add(f);}RefreshLibrary();SaveData();}
 void Search_Changed(object sender,TextChangedEventArgs e){if(!loading)RefreshLibrary();}
 void Library_Changed(object sender,SelectionChangedEventArgs e){if(Library.SelectedItem!=null&&Playlist!=null)Playlist.SelectedIndex=-1;}
 void Folder_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;var d=new OpenFolderDialog();if(d.ShowDialog()==true){try{ImportFiles(Directory.EnumerateFiles(d.FolderName,"*",SearchOption.AllDirectories).Where(f=>new[]{".mp4",".mov",".mkv",".avi",".ts",".mxf",".webm"}.Contains(Path.GetExtension(f).ToLowerInvariant())));}catch(Exception ex){Diagnostic.Text=ex.Message;}}}
 void Library_Drop(object sender,DragEventArgs e){if(e.Data.GetData(DataFormats.FileDrop) is string[] paths)ImportFiles(paths);}
 void AddLibrary_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;if(selected!=null&&Library.SelectedItem is MediaItem m){selected.Files.Add(m.Path);RefreshLists();SaveData();}}
 void Pause_Click(object sender,RoutedEventArgs e)=>Preview.Pause();
 void Resume_Click(object sender,RoutedEventArgs e)=>Preview.Play();
 void Seek_Changed(object sender,RoutedPropertyChangedEventArgs<double> e){if(!loading&&!seeking&&Preview?.NaturalDuration.HasTimeSpan==true)Preview.Position=TimeSpan.FromSeconds(e.NewValue);}
 void PreviewVolume_Changed(object sender,RoutedPropertyChangedEventArgs<double> e){if(Preview!=null)Preview.Volume=e.NewValue;}
 void PreviewFull_Click(object sender,RoutedEventArgs e){if(Preview.Source==null)return;var media=new MediaElement{LoadedBehavior=MediaState.Manual,Source=Preview.Source,Stretch=System.Windows.Media.Stretch.Uniform,Volume=Preview.Volume};var w=new Window{WindowState=WindowState.Maximized,WindowStyle=WindowStyle.None,Background=System.Windows.Media.Brushes.Black,Content=media};var pos=Preview.Position;Preview.Pause();media.MediaOpened+=(_,_)=>{media.Position=pos;media.Play();};w.KeyDown+=(_,eventArgs)=>{if(eventArgs.Key==System.Windows.Input.Key.Escape)w.Close();};w.Closed+=(_,_)=>media.Stop();w.Show();}
 void ProgramFull_Click(object sender,RoutedEventArgs e){if(programFull!=null){programFull.Activate();return;}fullImage=new Image{Source=ProgramFrame.Source,Stretch=System.Windows.Media.Stretch.Uniform};var w=new Window{WindowState=WindowState.Maximized,WindowStyle=WindowStyle.None,Background=System.Windows.Media.Brushes.Black,Content=fullImage};programFull=w;w.KeyDown+=(_,args)=>{if(args.Key==System.Windows.Input.Key.Escape)w.Close();};w.Closed+=(_,_)=>{programFull=null;fullImage=null;};w.Show();}
 void ReadFrame(ChannelRun r){try{if(!File.Exists(r.Frame))return;using var stream=new FileStream(r.Frame,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();ProgramFrame.Source=bitmap;if(fullImage!=null)fullImage.Source=bitmap;}catch{}}
 void BackupFile_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;var d=new OpenFileDialog{Filter="Video|*.mp4;*.mov;*.mkv;*.avi;*.ts"};if(d.ShowDialog()==true)BackupPath.Text=d.FileName;}
 void ConfigurePrimaryRetry_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
 var enabled=new System.Windows.Controls.CheckBox{Content="Retry available local primary media after automatic failover",IsChecked=c.AutoPrimaryRetry};panel.Children.Add(enabled);
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Retry delay (30–600 seconds)"});var input=new System.Windows.Controls.TextBox{Text=c.PrimaryRetrySeconds.ToString()};panel.Children.Add(input);
 var save=new Button{Content="SAVE",Margin=new Thickness(0,12,0,0)};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="Primary recovery settings",Width=500,SizeToContent=SizeToContent.Height,Content=panel};
 save.Click+=(_,_)=>{if(!int.TryParse(input.Text,out var seconds)||seconds<30||seconds>600){MessageBox.Show("Enter 30–600 seconds.");return;}c.AutoPrimaryRetry=enabled.IsChecked==true;c.PrimaryRetrySeconds=seconds;SaveData();w.Close();};w.ShowDialog();
 }
 void ReturnPrimary_Click(object sender,RoutedEventArgs e){if(!CanOperateChannel())return;
 if(selected==null||!running.TryGetValue(selected,out var r))return;
 if(!string.Equals(r.Clip,selected.Backup,StringComparison.OrdinalIgnoreCase)){Diagnostic.Text="Channel is not playing the configured backup.";return;}
 if(selected.Files.Count==0||!selected.Files.Any(f=>!string.Equals(f,selected.Backup,StringComparison.OrdinalIgnoreCase)&&(IsNetworkInput(f)||File.Exists(f)))){Diagnostic.Text="No available primary programme.";return;}
 var index=Enumerable.Range(0,selected.Files.Count).Select(i=>(Math.Max(0,r.Index)+i)%selected.Files.Count).First(i=>!string.Equals(selected.Files[i],selected.Backup,StringComparison.OrdinalIgnoreCase)&&(IsNetworkInput(selected.Files[i])||File.Exists(selected.Files[i])));
 r.AutomaticBackupSince=null;r.Index=index;r.Emergency=false;r.BackupUsed=false;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;r.Skip=true;StopProcess(r);Log(selected.Name+" operator return to primary playlist");
 }
 void Emergency_Click(object sender,RoutedEventArgs e){if(!CanOperateChannel())return;if(selected==null)return;ApplyFields();if(!File.Exists(selected.Backup)){Diagnostic.Text="Select a valid backup clip first.";return;}if(running.TryGetValue(selected,out var r)){r.AutomaticBackupSince=null;r.PendingEvent=null;r.RepeatEvent=null;r.ActiveEvent=null;r.ResumeClip="";r.Reapply=false;r.Emergency=true;r.Skip=true;StopProcess(r);}else{var run=new ChannelRun{Emergency=true};try{if(selected.Files.Count==0)selected.Files.Add(selected.Backup);Launch(selected,run);running[selected]=run;SaveEnterpriseActiveChannels();}catch(Exception ex){Diagnostic.Text=ex.Message;}}Log(selected.Name+" EMERGENCY");}
 void BackupConfig_Click(object sender,RoutedEventArgs e){ApplyFields();SaveData();var d=new SaveFileDialog{Filter="JSON configuration|*.json",FileName="JAPZ-channels.json"};if(d.ShowDialog()==true)try{File.Copy(Path.Combine(directory,"channels.json"),d.FileName,true);}catch(Exception ex){Diagnostic.Text=ex.Message;}}
 void RestoreConfig_Click(object sender,RoutedEventArgs e){if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}if(running.Count>0){Diagnostic.Text="Stop channels before restoring.";return;}var d=new OpenFileDialog{Filter="JSON configuration|*.json"};if(d.ShowDialog()==true)try{var restored=JsonSerializer.Deserialize<List<ChannelProfile>>(File.ReadAllText(d.FileName));if(restored==null||restored.Count==0)throw new Exception("Empty configuration");loading=true;selected=null;profiles.Clear();profiles.AddRange(restored);Channels.Items.Clear();foreach(var p in profiles)Channels.Items.Add(p);loading=false;Channels.SelectedIndex=0;SaveData();}catch(Exception ex){loading=false;Diagnostic.Text=ex.Message;}}
 void Logs_Click(object sender,RoutedEventArgs e){var path=Path.Combine(directory,"activity.log");if(!File.Exists(path))File.WriteAllText(path,"JAPZ Activity Log"+Environment.NewLine);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}

 static void EndRun(ChannelRun r){StopProcess(r);StopDecoder(r);try{r.Process?.Dispose();if(r.Display!=null&&!r.Display.HasExited)r.Display.Kill();r.Display?.Dispose();if(File.Exists(r.Frame))File.Delete(r.Frame);}catch{}}
 readonly Dictionary<string,BitmapSource> thumbs=new();
 async System.Threading.Tasks.Task LoadThumbnails(List<MediaItem> items){foreach(var m in items){if(!thumbs.TryGetValue(m.Path,out var bmp)){bmp=await System.Threading.Tasks.Task.Run(()=>MakeThumb(m.Path));if(bmp!=null)thumbs[m.Path]=bmp;}m.Thumbnail=bmp;}if(ReferenceEquals(Library.ItemsSource,items))Library.Items.Refresh();}
 BitmapSource? MakeThumb(string file){try{var path=Path.Combine(directory,"thumb-"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(file)))+".jpg");if(!File.Exists(path)){var info=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true};foreach(var arg in new[]{"-v","error","-y","-i",file,"-frames:v","1","-vf","scale=160:-2",path})info.ArgumentList.Add(arg);using var p=Process.Start(info)!;if(!p.WaitForExit(8000)){p.Kill();return null;}}using var f=File.OpenRead(path);var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=f;b.EndInit();b.Freeze();return b;}catch{return null;}}
 void Day_Changed(object sender,SelectionChangedEventArgs e){if(EventDay!=null&&DaySelector?.SelectedItem is ComboBoxItem item)EventDay.Text=item.Content.ToString()??"Daily";}
 void LogoGeometry_Changed(object sender,TextChangedEventArgs e){if(LogoCanvas!=null)UpdateLogoSample();}
 void LogoCanvas_SizeChanged(object sender,SizeChangedEventArgs e)=>UpdateLogoSample();
 void LogoCanvas_Click(object sender,System.Windows.Input.MouseButtonEventArgs e){if(!CanConfigure())return;if(LogoCanvas.ActualWidth<=0||LogoCanvas.ActualHeight<=0)return;var p=e.GetPosition(LogoCanvas);var g=Ints(LogoGeometry.Text,new[]{1098,22,160},0,1280);LogoGeometry.Text=$"{(int)(p.X*1280/LogoCanvas.ActualWidth)},{(int)(p.Y*720/LogoCanvas.ActualHeight)},{g[2]}";}
 void UpdateLogoSample(){if(LogoGeometry==null||LogoCanvas==null||LogoMarker==null||LogoSample==null)return;var g=Ints(LogoGeometry.Text,new[]{1098,22,160},0,1280);var w=Math.Max(2,g[2])*LogoCanvas.ActualWidth/1280;foreach(var item in new FrameworkElement[]{LogoSample,LogoMarker}){item.Width=w;item.Height=w;Canvas.SetLeft(item,g[0]*LogoCanvas.ActualWidth/1280);Canvas.SetTop(item,g[1]*LogoCanvas.ActualHeight/720);}try{LogoSample.Source=File.Exists(LogoPath.Text)?new BitmapImage(new Uri(LogoPath.Text)):null;}catch{}}

 static bool IsDue(TimedEvent ev,DateTime now)=>(ev.Date.HasValue?ev.Date.Value.Date==now.Date:ev.Day.Equals("Daily",StringComparison.OrdinalIgnoreCase)||ev.Day.Equals(now.DayOfWeek.ToString(),StringComparison.OrdinalIgnoreCase))&&ev.Time==now.ToString("HH:mm");
 static string EventKey(TimedEvent ev,DateTime now)=>now.ToString("yyyyMMdd")+"|"+ev.Time+"|"+ev.Type+"|"+ev.Value;

 static string EscapeTee(string s)=>s.Replace("\\","\\\\").Replace("|","\\|").Replace("'","\\'");
 static void StopDecoder(ChannelRun r){try{if(r.Decoder!=null&&!r.Decoder.HasExited){r.Decoder.Kill();r.Decoder.WaitForExit(1000);}r.Decoder?.Dispose();}catch{}r.Decoder=null;}
 void StartDecoder(ChannelRun r,int port){StopDecoder(r);r.BlackSignal=false;r.FrozenSignal=false;r.SilentSignal=false;var info=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};foreach(var arg in new[]{"-hide_banner","-loglevel","info","-nostdin","-probesize","500000","-analyzeduration","1000000","-i","udp://127.0.0.1:"+port+"?fifo_size=1000000&overrun_nonfatal=1","-an","-vf","blackdetect=d=2:pix_th=0.10,freezedetect=n=-60dB:d=5,fps=8,scale=640:-2","-c:v","mjpeg","-f","image2","-update","1","-atomic_writing","1","-y",r.Frame})info.ArgumentList.Add(arg);var p=new Process{StartInfo=info};p.ErrorDataReceived+=(_,args)=>{if(args.Data!=null){if(args.Data.Contains("black_start:"))r.BlackSignal=true;if(args.Data.Contains("black_end:"))r.BlackSignal=false;if(args.Data.Contains("freeze_start"))r.FrozenSignal=true;if(args.Data.Contains("freeze_end"))r.FrozenSignal=false;}if(args.Data!=null&&(args.Data.Contains("black_start:")||args.Data.Contains("black_end:")||args.Data.Contains("freeze_start")||args.Data.Contains("freeze_end")||args.Data.Contains("Error",StringComparison.OrdinalIgnoreCase)))Log("Program receiver: "+args.Data);};if(!p.Start())throw new Exception("Program receiver failed");p.BeginErrorReadLine();r.Decoder=p;}
}
