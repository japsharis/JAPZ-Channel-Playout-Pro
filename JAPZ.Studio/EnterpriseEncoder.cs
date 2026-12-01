using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 readonly Dictionary<string,bool> encoderTests=new();
 string[] EncoderArguments(ChannelProfile c){
  var encoder=c.Encoder switch {"NVIDIA"=>"h264_nvenc","Intel"=>"h264_qsv","AMD"=>"h264_amf",_=>"libx264"};
  if(encoder!="libx264"){
   if(!encoderTests.TryGetValue(encoder,out var ok)){
    ok=ProbeEncoder(encoder);encoderTests[encoder]=ok;
   }
   if(ok)return new[]{"-c:v",encoder,"-b:v","4500k"};
   Log(c.Name+" "+encoder+" unavailable; using CPU");
  }
  return new[]{"-c:v","libx264","-preset","veryfast","-tune","zerolatency"};
 }
 bool ProbeEncoder(string encoder){
  try{
   var info=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true};
   foreach(var arg in new[]{"-hide_banner","-loglevel","error","-f","lavfi","-i","color=size=1280x720:rate=25","-frames:v","3","-pix_fmt","yuv420p","-c:v",encoder,"-f","null","-"})info.ArgumentList.Add(arg);
   using var p=Process.Start(info)!;
   if(!p.WaitForExit(8000)){p.Kill(true);return false;}return p.ExitCode==0;
  }catch{return false;}
 }
 void TestEncoder_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;
  if(selected==null)return;ApplyFields();encoderTests.Clear();
  var args=EncoderArguments(selected);MessageBox.Show("Selected: "+selected.Encoder+"\nEffective encoder: "+args[1],"Encoder test");
 }
}
