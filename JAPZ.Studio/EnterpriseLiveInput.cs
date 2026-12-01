using System;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 static bool IsCaptureInput(string value)=>value.StartsWith("dshow:",StringComparison.OrdinalIgnoreCase)&&value.Length>6;
 static bool IsNetworkInput(string value)=>IsCaptureInput(value)||Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme is "http" or "https" or "rtsp" or "rtmp" or "srt" or "udp";
 void TakeLiveInput_Click(object sender,RoutedEventArgs e){
  if(selected==null||Playlist.SelectedItem is not MediaItem item||!IsNetworkInput(item.Path)){MessageBox.Show("Select a live input in the playlist first.");return;}
  if(!running.TryGetValue(selected,out var run)){MessageBox.Show("Start the channel first.");return;}
  run.PendingEvent=null;run.RepeatEvent=null;run.ActiveEvent=null;run.ResumeClip=item.Path;run.ResumeOffset=TimeSpan.Zero;run.Reapply=true;run.Skip=true;StopProcess(run);Log(selected.Name+" manual live input take");
 }
 void AddLiveInput_Click(object sender,RoutedEventArgs e){
  if(!CanConfigure()||selected==null)return;
  var panel=new StackPanel{Margin=new Thickness(20)};
  var url=new TextBox{MinWidth=420,Margin=new Thickness(0,10,0,10)};
  var add=new Button{Content="ADD LIVE INPUT TO PLAYLIST",Padding=new Thickness(10)};
  var w=new Window{Title="JAPZ V5 | Network live input",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  panel.Children.Add(new TextBlock{Text="Stream URL or dshow:video=Device Name:audio=Audio Device"});panel.Children.Add(url);panel.Children.Add(add);
  add.Click+=(_,_)=>{var value=url.Text.Trim();if(!CanConfigure())return;if(!IsNetworkInput(value)){MessageBox.Show("Enter a supported stream URL or DirectShow device specification.");return;}selected.Files.Add(value);SaveData();RefreshLists();w.Close();};w.ShowDialog();
 }
}
