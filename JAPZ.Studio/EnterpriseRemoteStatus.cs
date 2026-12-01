using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace JAPZ.Studio;
public partial class MainWindow {
 DispatcherTimer? remoteStatusTimer;
 void RemoteDashboard_Click(object sender,RoutedEventArgs e){
 var d=new Microsoft.Win32.OpenFileDialog{Title="Open authorized remote channel status JSON",Filter="JSON|*.json"};if(d.ShowDialog()!=true)return;
 var path=d.FileName;var panel=new System.Windows.Controls.DockPanel{Margin=new Thickness(16)};
 var status=new System.Windows.Controls.TextBlock{FontSize=16,Margin=new Thickness(0,0,0,12)};System.Windows.Controls.DockPanel.SetDock(status,System.Windows.Controls.Dock.Top);panel.Children.Add(status);
 var grid=new System.Windows.Controls.DataGrid{IsReadOnly=true,AutoGenerateColumns=true,CanUserAddRows=false};panel.Children.Add(grid);
 var w=new Window{Owner=this,Title="JAPZ | Remote broadcast dashboard",Width=850,Height=480,Content=panel};
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};bool busy=false;
 async void Refresh(){if(busy)return;busy=true;try{
 var json=await System.Threading.Tasks.Task.Run(()=>File.ReadAllText(path));using var doc=JsonDocument.Parse(json);var root=doc.RootElement;var age=DateTime.UtcNow-root.GetProperty("GeneratedUtc").GetDateTime().ToUniversalTime();
 status.Text=age.TotalSeconds>20?"STALE — last update "+(int)age.TotalSeconds+" seconds ago":"CONNECTED — last update "+(int)Math.Max(0,age.TotalSeconds)+" seconds ago";
 grid.ItemsSource=root.GetProperty("Channels").EnumerateArray().Select(c=>new{Channel=c.GetProperty("Channel").GetString(),OnAir=c.GetProperty("OnAir").GetBoolean(),BlackVideo=c.GetProperty("Black").GetBoolean(),FrozenVideo=c.GetProperty("Frozen").GetBoolean(),AudioSilence=c.GetProperty("Silent").GetBoolean()}).ToArray();
 }catch(Exception ex){status.Text="UNAVAILABLE — "+ex.Message;grid.ItemsSource=null;}finally{busy=false;}}
 timer.Tick+=(_,_)=>Refresh();w.Closed+=(_,_)=>timer.Stop();w.Show();Refresh();timer.Start();
 }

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
