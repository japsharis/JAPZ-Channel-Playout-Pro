using System;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 static bool IsCaptureInput(string value)=>value.StartsWith("dshow:",StringComparison.OrdinalIgnoreCase)&&value.Length>6;
 static bool IsNetworkInput(string value)=>IsCaptureInput(value)||Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme is "http" or "https" or "rtsp" or "rtmp" or "srt" or "udp";
 void TakeLiveInput_Click(object sender,RoutedEventArgs e){
 if(!CanOperateChannel())return;
  if(selected==null||Playlist.SelectedItem is not MediaItem item||!IsNetworkInput(item.Path)){MessageBox.Show("Select a live input in the playlist first.");return;}
  if(!running.TryGetValue(selected,out var run)){MessageBox.Show("Start the channel first.");return;}
  run.PendingEvent=null;run.RepeatEvent=null;run.ActiveEvent=null;run.ResumeClip=item.Path;run.ResumeOffset=TimeSpan.Zero;run.Reapply=true;run.Skip=true;StopProcess(run);Log(selected.Name+" manual live input take");
 }
 async void DiscoverCaptureDevices(System.Windows.Controls.TextBox target,System.Windows.Controls.Button button){
 button.IsEnabled=false;
 try{
 var info=new System.Diagnostics.ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
 foreach(var arg in new[]{"-hide_banner","-list_devices","true","-f","dshow","-i","dummy"})info.ArgumentList.Add(arg);
 using var p=System.Diagnostics.Process.Start(info)!;
 var read=p.StandardError.ReadToEndAsync();
 using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(10));
 try{await p.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){p.Kill(true);throw new Exception("Device discovery timed out.");}
 var output=await read;
 var video=new System.Collections.Generic.List<string>();var audio=new System.Collections.Generic.List<string>();
 foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(output,"\\\"([^\\\"]+)\\\"\\s+\\((video|audio)\\)")){
 if(m.Groups[2].Value=="video")video.Add(m.Groups[1].Value);else audio.Add(m.Groups[1].Value);}
 if(video.Count==0){MessageBox.Show("No DirectShow video devices detected. Check the driver and connection.");return;}
 var panel=new StackPanel{Margin=new Thickness(20)};
 var v=new ComboBox{ItemsSource=video,SelectedIndex=0,MinWidth=350};audio.Insert(0,"(none)");var a=new ComboBox{ItemsSource=audio,SelectedIndex=0};
 panel.Children.Add(new TextBlock{Text="Video capture device"});panel.Children.Add(v);panel.Children.Add(new TextBlock{Text="Audio capture device",Margin=new Thickness(0,10,0,0)});panel.Children.Add(a);
 var use=new Button{Content="USE SELECTED DEVICE",Margin=new Thickness(0,12,0,0)};panel.Children.Add(use);
 var dialog=new Window{Owner=Window.GetWindow(target),Title="JAPZ | Detected capture devices",SizeToContent=SizeToContent.WidthAndHeight,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 use.Click+=(_,_)=>{target.Text="dshow:video="+v.SelectedItem+(a.SelectedIndex>0?":audio="+a.SelectedItem:"");dialog.Close();};dialog.ShowDialog();
 }catch(Exception ex){MessageBox.Show(ex.Message,"Capture discovery");}finally{button.IsEnabled=true;}
 }
 void AddLiveInput_Click(object sender,RoutedEventArgs e){
  if(!CanConfigure()||selected==null)return;
  var panel=new StackPanel{Margin=new Thickness(20)};
  var url=new TextBox{MinWidth=420,Margin=new Thickness(0,10,0,10)};
  var add=new Button{Content="ADD LIVE INPUT TO PLAYLIST",Padding=new Thickness(10)};
  var w=new Window{Title="JAPZ V5 | Network live input",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  panel.Children.Add(new TextBlock{Text="Stream URL or dshow:video=Device Name:audio=Audio Device"});panel.Children.Add(url);var discover=new Button{Content="DETECT CAPTURE DEVICES",Margin=new Thickness(0,0,0,8)};discover.Click+=(_,_)=>DiscoverCaptureDevices(url,discover);panel.Children.Add(discover);panel.Children.Add(add);
  add.Click+=(_,_)=>{var value=url.Text.Trim();if(!CanConfigure())return;if(!IsNetworkInput(value)){MessageBox.Show("Enter a supported stream URL or DirectShow device specification.");return;}selected.Files.Add(value);SaveData();RefreshLists();w.Close();};w.ShowDialog();
 }
}
