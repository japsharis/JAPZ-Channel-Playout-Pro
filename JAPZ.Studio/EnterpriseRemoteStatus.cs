using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace JAPZ.Studio;
public partial class MainWindow {
 DispatcherTimer? remoteStatusTimer;
 void RemoteStatus_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 if(remoteStatusTimer!=null){remoteStatusTimer.Stop();remoteStatusTimer=null;MessageBox.Show("Remote status export stopped.");return;}
 var d=new Microsoft.Win32.SaveFileDialog{Title="Select authorized shared folder for status JSON",FileName="JAPZ-channel-status.json",Filter="JSON|*.json"};
 if(d.ShowDialog()!=true)return;var path=d.FileName;
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
 timer.Tick+=(_,_)=>{
 try{
 var snapshot=new {GeneratedUtc=DateTime.UtcNow,Channels=profiles.Select(c=>{running.TryGetValue(c,out var r);return new {Channel=c.Name,OnAir=r?.Process!=null&&!r.Process.HasExited,Black=r?.BlackSignal??false,Frozen=r?.FrozenSignal??false,Silent=r?.SilentSignal??false};}).ToArray()};
 var json=JsonSerializer.Serialize(snapshot,new JsonSerializerOptions{WriteIndented=true});
 var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 _=System.Threading.Tasks.Task.Run(()=>{try{File.WriteAllText(temp,json);File.Move(temp,path,true);}catch{try{File.Delete(temp);}catch{}}});
 }catch(Exception ex){Log("Remote status: "+ex.Message);}
 };remoteStatusTimer=timer;timer.Start();MessageBox.Show("Status export enabled every five seconds. Use a restricted Windows shared folder. Click again to stop.");
 }
}
