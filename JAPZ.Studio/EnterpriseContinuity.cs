using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 void ToggleContinuousPlaylist_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;
 if(running.ContainsKey(selected)){MessageBox.Show("Stop the channel before changing playback mode.");return;}
 if(!selected.ContinuousPlaylist&&MessageBox.Show("Experimental mode: use only matching normalized MP4 files with no scheduled events. Next skips the entire batch. Individual programme timing and reports are unavailable. Enable?","Continuous playlist",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 selected.ContinuousPlaylist=!selected.ContinuousPlaylist;SaveData();MessageBox.Show(selected.ContinuousPlaylist?"Continuous playlist enabled for eligible files.":"Standard playlist mode enabled.");
 }
 void PlaylistContinuity_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;
 var files=selected.Files.ToArray();
 var panel=new DockPanel{Margin=new Thickness(16)};
 var status=new TextBlock{Text="Checking playlist compatibility...",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(status,Dock.Top);panel.Children.Add(status);
 var report=new TextBox{IsReadOnly=true,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};panel.Children.Add(report);
 var w=new Window{Owner=this,Title="JAPZ | Playlist continuity preflight",Width=900,Height=550,Content=panel};
 bool closed=false;w.Closed+=(_,_)=>closed=true;
 w.Loaded+=async (_,_)=>{
 var probe=Path.Combine(AppContext.BaseDirectory,"bin","ffprobe.exe");var signatures=new HashSet<string>();int failed=0,checkedCount=0;
 if(!File.Exists(probe)){status.Text="Bundled ffprobe not found.";return;}
 foreach(var file in files){
 if(closed)return;
 try{
 if(IsNetworkInput(file)||!File.Exists(file))throw new Exception("Live or missing source; not eligible for local concatenation.");
 var raw=await BroadcastProbe(probe,"-v","quiet","-show_streams","-of","json",file);
 using var doc=JsonDocument.Parse(raw);var streams=doc.RootElement.GetProperty("streams").EnumerateArray().ToArray();
 string Read(JsonElement el,string key)=>el.TryGetProperty(key,out var value)?value.ToString():"-";
 var video=streams.Where(x=>Read(x,"codec_type")=="video").ToArray();var audio=streams.Where(x=>Read(x,"codec_type")=="audio").ToArray();
 if(video.Length!=1||audio.Length!=1)throw new Exception("Expected one video and one audio stream.");
 var sig=string.Join("/",new[]{"codec_name","width","height","pix_fmt","r_frame_rate","time_base"}.Select(k=>Read(video[0],k)))+" | "+string.Join("/",new[]{"codec_name","sample_rate","channels","channel_layout","time_base"}.Select(k=>Read(audio[0],k)));
 signatures.Add(sig);checkedCount++;if(!closed)report.AppendText(Path.GetFileName(file)+" : "+sig+Environment.NewLine);
 }catch(Exception ex){failed++;if(!closed)report.AppendText(Path.GetFileName(file)+" : "+ex.Message+Environment.NewLine);}
 if(!closed)status.Text=$"Checked {checkedCount+failed}/{files.Length}";
 }
 if(!closed)status.Text=$"{checkedCount} inspected | {failed} excluded | {signatures.Count} stream format groups. "+(failed==0&&signatures.Count==1?"Matching basic formats; further timestamp and codec validation required.":"Normalization or separate playback required.")+" Diagnostic only; current playout unchanged.";
 };w.ShowDialog();
 }
}
