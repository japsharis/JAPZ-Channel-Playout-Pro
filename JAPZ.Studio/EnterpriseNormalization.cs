using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 void NormalizeMedia_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;
 var c=selected;var height=c.OutputHeight is 1080 or 2160?c.OutputHeight:720;var width=height*16/9;var fps=Math.Clamp(c.OutputFps,24,60);
 var picker=new OpenFileDialog{Multiselect=true,Filter="Video files|*.mp4;*.mkv;*.mov;*.avi;*.ts;*.webm"};
 if(picker.ShowDialog()!=true)return;
 var folder=Path.Combine(directory,"NormalizedMedia");Directory.CreateDirectory(folder);
 var panel=new StackPanel{Margin=new Thickness(16)};
 var status=new TextBlock{Text=$"{width} x {height} / {fps} fps / H.264 + AAC stereo",TextWrapping=TextWrapping.Wrap};panel.Children.Add(status);
 var progress=new ProgressBar{Minimum=0,Maximum=picker.FileNames.Length,Height=18,Margin=new Thickness(0,12,0,12)};panel.Children.Add(progress);
 var cancel=new Button{Content="CANCEL"};panel.Children.Add(cancel);
 var w=new Window{Owner=this,Title="JAPZ | Media normalization",Width=600,SizeToContent=SizeToContent.Height,Content=panel};
 bool cancelled=false,busy=true;Process? active=null;
 void Cancel(){cancelled=true;try{if(active!=null&&!active.HasExited)active.Kill(true);}catch{}}
 cancel.Click+=(_,_)=>{if(busy)Cancel();else w.Close();};w.Closing+=(_,e2)=>{if(busy){e2.Cancel=true;Cancel();}};
 w.Loaded+=async (_,_)=>{
 int ok=0,failed=0;
 foreach(var source in picker.FileNames){
 if(cancelled)break;
 var target=Path.Combine(folder,Path.GetFileNameWithoutExtension(source)+"-"+Guid.NewGuid().ToString("N")+".mp4");
 try{
 status.Text="Normalizing "+Path.GetFileName(source);
 var probe=Path.Combine(AppContext.BaseDirectory,"bin","ffprobe.exe");
 var raw=await BroadcastProbe(probe,"-v","quiet","-show_streams","-of","json",source);
 using var metadata=System.Text.Json.JsonDocument.Parse(raw);
 bool hasAudio=metadata.RootElement.GetProperty("streams").EnumerateArray().Any(x=>x.TryGetProperty("codec_type",out var type)&&type.GetString()=="audio");
 using var p=new Process{StartInfo=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true}};
 foreach(var arg in new[]{"-nostdin","-hide_banner","-loglevel","error","-i",source})p.StartInfo.ArgumentList.Add(arg);
 if(!hasAudio)foreach(var arg in new[]{"-f","lavfi","-i","anullsrc=channel_layout=stereo:sample_rate=48000"})p.StartInfo.ArgumentList.Add(arg);
 foreach(var arg in new[]{"-map","0:v:0","-map",hasAudio?"0:a:0":"1:a:0","-vf",$"scale={width}:{height}:force_original_aspect_ratio=decrease,pad={width}:{height}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps={fps}","-c:v","libx264","-preset","veryfast","-crf","20","-pix_fmt","yuv420p","-g",(fps*2).ToString(),"-c:a","aac","-ar","48000","-ac","2","-b:a","192k","-movflags","+faststart","-shortest",target})p.StartInfo.ArgumentList.Add(arg);
 p.Start();active=p;var errors=p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();var error=await errors;active=null;
 if(cancelled||p.ExitCode!=0||!File.Exists(target))throw new Exception(cancelled?"Cancelled":error);
 c.Library.Add(target);SaveData();ok++;
 }catch(Exception ex){active=null;failed++;try{File.Delete(target);}catch{}Log("Normalization: "+ex.Message);}
 progress.Value++;
 }
 busy=false;cancel.Content="CLOSE";status.Text=$"Completed: {ok} | Failed or cancelled: {failed}. Files saved in {folder}. Original media preserved. Silent sources receive generated stereo audio.";
 };w.ShowDialog();
 }
}
