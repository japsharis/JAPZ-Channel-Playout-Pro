using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace JAPZ.Studio;
public partial class MainWindow {
 DispatcherTimer? remoteStatusTimer;
 byte[] ReadRemoteKey(){
 var path=Path.Combine(directory,"remote-auth.dpapi");
 if(!File.Exists(path))throw new Exception("Configure a shared remote authentication key first.");
 var key=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);if(key.Length!=32)throw new Exception("Invalid remote key.");return key;
 }
 void RemoteKey_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var box=new System.Windows.Controls.PasswordBox{Margin=new Thickness(8)};
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(12)};
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Paste a shared 32-byte Base64 key, or generate a new key for secure transfer.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(box);
 var generate=new System.Windows.Controls.Button{Content="GENERATE AND COPY KEY"};panel.Children.Add(generate);
 var save=new System.Windows.Controls.Button{Content="SAVE KEY"};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="Remote authentication",Width=480,SizeToContent=SizeToContent.Height,Content=panel};
 generate.Click+=(_,_)=>{try{box.Password=Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));Clipboard.SetText(box.Password);}catch(Exception ex){MessageBox.Show(ex.Message);}};
 save.Click+=(_,_)=>{try{var key=Convert.FromBase64String(box.Password.Trim());if(key.Length!=32)throw new Exception("Expected 32 bytes.");File.WriteAllBytes(Path.Combine(directory,"remote-auth.dpapi"),System.Security.Cryptography.ProtectedData.Protect(key,null,System.Security.Cryptography.DataProtectionScope.CurrentUser));var legacy=Path.Combine(directory,"remote-auth.key");if(File.Exists(legacy))File.Delete(legacy);w.DialogResult=true;}catch(Exception ex){MessageBox.Show(ex.Message);}};w.ShowDialog();
 }
 void RemoteRequest_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
 var channel=new System.Windows.Controls.TextBox{Margin=new Thickness(0,6,0,8)};
 var action=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"Start","Stop","Next","Emergency backup"},SelectedIndex=0};
 panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Remote channel name"});panel.Children.Add(channel);panel.Children.Add(action);
 var save=new System.Windows.Controls.Button{Content="SAVE REQUEST",Margin=new Thickness(0,12,0,0)};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="JAPZ | Remote operation request",Width=420,SizeToContent=SizeToContent.Height,Content=panel};
 save.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(channel.Text))return;var d=new Microsoft.Win32.SaveFileDialog{Filter="JSON request|*.json",FileName="JAPZ-request-"+Guid.NewGuid().ToString("N")+".json"};if(d.ShowDialog()!=true)return;try{var payload=JsonSerializer.Serialize(new{Id=Guid.NewGuid(),CreatedUtc=DateTime.UtcNow,Channel=channel.Text.Trim(),Action=action.SelectedItem as string});var signature=Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(ReadRemoteKey(),System.Text.Encoding.UTF8.GetBytes(payload)));File.WriteAllText(d.FileName,JsonSerializer.Serialize(new{Payload=payload,Signature=signature}));w.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};w.ShowDialog();
 }
 void ReviewRemoteRequest_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var d=new Microsoft.Win32.OpenFileDialog{Filter="JSON request|*.json"};if(d.ShowDialog()!=true)return;
 try{
 if(new FileInfo(d.FileName).Length>16384)throw new Exception("Request too large.");
 using var envelope=JsonDocument.Parse(File.ReadAllText(d.FileName));var payload=envelope.RootElement.GetProperty("Payload").GetString()??throw new Exception("Missing payload.");var signature=Convert.FromBase64String(envelope.RootElement.GetProperty("Signature").GetString()??"");var expected=System.Security.Cryptography.HMACSHA256.HashData(ReadRemoteKey(),System.Text.Encoding.UTF8.GetBytes(payload));if(!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(signature,expected))throw new Exception("Remote authentication failed.");using var doc=JsonDocument.Parse(payload);var root=doc.RootElement;
 var id=root.GetProperty("Id").GetGuid();var created=root.GetProperty("CreatedUtc").GetDateTime().ToUniversalTime();var age=DateTime.UtcNow-created;
 if(age.TotalMinutes>5||age.TotalSeconds< -30)throw new Exception("Expired or future-dated request.");
 var name=root.GetProperty("Channel").GetString();var action=root.GetProperty("Action").GetString();
 var c=profiles.SingleOrDefault(x=>x.Name==name)??throw new Exception("Unknown channel.");
 if(action is not ("Start" or "Stop" or "Next" or "Emergency backup"))throw new Exception("Unsupported action.");
 var folder=Path.Combine(directory,"remote-reviewed");Directory.CreateDirectory(folder);var marker=Path.Combine(folder,id.ToString("N")+".txt");
 if(File.Exists(marker))throw new Exception("Request already reviewed.");
 if(MessageBox.Show("AUTHENTICATED SHARED-KEY REQUEST — confirm intended operation.\nChannel: "+name+"\nAction: "+action+"\nApprove and execute this operation locally?","Remote request review",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
 using(var stream=new FileStream(marker,FileMode.CreateNew)){}
 Channels.SelectedItem=c;
 if(selected!=c)throw new Exception("Channel selection failed.");
 switch(action){case "Start":Start_Click(sender,e);break;case "Stop":Stop_Click(sender,e);break;case "Next":Next_Click(sender,e);break;case "Emergency backup":Emergency_Click(sender,e);break;}
 var active=running.TryGetValue(c,out var run)&&run.Process!=null&&!run.Process.HasExited;
 var acknowledgement=JsonSerializer.Serialize(new{Id=id,Channel=name,Action=action,ReviewedUtc=DateTime.UtcNow,Result="Local command invoked",EncoderActive=active});
 var ackSignature=Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(ReadRemoteKey(),System.Text.Encoding.UTF8.GetBytes("ACK:"+acknowledgement)));File.WriteAllText(Path.Combine(folder,id.ToString("N")+".json"),JsonSerializer.Serialize(new{Payload=acknowledgement,Signature=ackSignature}));
 Log("Remote request invoked "+id+" "+name+" "+action);
 MessageBox.Show("Local command invoked. Verify programme output in the confidence monitor.");
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 void VerifyRemoteAck_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var d=new Microsoft.Win32.OpenFileDialog{Filter="JSON acknowledgement|*.json"};if(d.ShowDialog()!=true)return;
 try{if(new FileInfo(d.FileName).Length>16384)throw new Exception("Acknowledgement too large.");using var doc=JsonDocument.Parse(File.ReadAllText(d.FileName));var payload=doc.RootElement.GetProperty("Payload").GetString()??throw new Exception("Missing payload.");var signature=Convert.FromBase64String(doc.RootElement.GetProperty("Signature").GetString()??"");var expected=System.Security.Cryptography.HMACSHA256.HashData(ReadRemoteKey(),System.Text.Encoding.UTF8.GetBytes("ACK:"+payload));if(!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(signature,expected))throw new Exception("Acknowledgement authentication failed.");MessageBox.Show(payload,"Authenticated acknowledgement — match request ID");}catch(Exception ex){MessageBox.Show(ex.Message);}
 }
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
