using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 readonly Dictionary<string,bool> encoderTests=new();
 string[] EncoderArguments(ChannelProfile c){
  var bitrate=Math.Clamp(c.VideoKbps,500,80000).ToString()+"k";
  var encoder=c.Encoder switch {"NVIDIA"=>"h264_nvenc","Intel"=>"h264_qsv","AMD"=>"h264_amf",_=>"libx264"};
  if(encoder!="libx264"){
   if(!encoderTests.TryGetValue(encoder,out var ok)){
    ok=ProbeEncoder(encoder);encoderTests[encoder]=ok;
   }
   if(ok)return new[]{"-c:v",encoder,"-b:v",bitrate};
   Log(c.Name+" "+encoder+" unavailable; using CPU");
  }
  return new[]{"-c:v","libx264","-preset","veryfast","-tune","zerolatency","-b:v",bitrate};
 }
 bool ProbeEncoder(string encoder){
  try{
   var info=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true};
   foreach(var arg in new[]{"-hide_banner","-loglevel","error","-f","lavfi","-i","color=size=1280x720:rate=25","-frames:v","3","-pix_fmt","yuv420p","-c:v",encoder,"-f","null","-"})info.ArgumentList.Add(arg);
   using var p=Process.Start(info)!;
   if(!p.WaitForExit(8000)){p.Kill(true);return false;}return p.ExitCode==0;
  }catch{return false;}
 }
 void ConfigureEncoding_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var panel=new StackPanel{Margin=new Thickness(20)};
 panel.Children.Add(new TextBlock{Text="Video bitrate (500–80000 kbps)"});
 var bitrate=new TextBox{Text=c.VideoKbps.ToString(),Margin=new Thickness(0,6,0,12)};panel.Children.Add(bitrate);
 panel.Children.Add(new TextBlock{Text="Output frames per second"});
 var fps=new ComboBox{ItemsSource=new[]{24,25,30,50,60},SelectedItem=c.OutputFps,Margin=new Thickness(0,6,0,12)};panel.Children.Add(fps);
 var save=new Button{Content="SAVE ENCODING SETTINGS"};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="JAPZ | "+c.Name+" encoding settings",Width=440,Height=270,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 save.Click+=(_,_)=>{if(!int.TryParse(bitrate.Text,out var b)||b<500||b>80000||fps.SelectedItem is not int f){MessageBox.Show("Select a valid bitrate and frame rate.");return;}c.VideoKbps=b;c.OutputFps=f;SaveData();w.Close();};w.ShowDialog();
 }
 void TestEncoder_Click(object sender,RoutedEventArgs e){if(!CanConfigure())return;
  if(selected==null)return;ApplyFields();encoderTests.Clear();
  var args=EncoderArguments(selected);MessageBox.Show("Selected: "+selected.Encoder+"\nEffective encoder: "+args[1],"Encoder test");
 }
}
