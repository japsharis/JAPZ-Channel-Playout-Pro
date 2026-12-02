using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 async Task<string> BroadcastProbe(string exe,params string[] args){
 using var p=new Process{StartInfo=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true}};
 foreach(var a in args)p.StartInfo.ArgumentList.Add(a);
 p.Start();var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
 if(await Task.WhenAny(p.WaitForExitAsync(),Task.Delay(12000)) is Task finished&&!p.HasExited){try{p.Kill(true);}catch{}return "Probe timed out.";}
 return await stdout+"\n"+await stderr;
 }
 void BroadcastHardware_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure())return;
 var panel=new DockPanel{Margin=new Thickness(16)};
 var refresh=new Button{Content="SCAN BROADCAST HARDWARE",Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(refresh,Dock.Top);panel.Children.Add(refresh);
 var report=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,AcceptsReturn=true};panel.Children.Add(report);
 var w=new Window{Owner=this,Title="JAPZ | Broadcast hardware diagnostics",Width=820,Height=600,Content=panel};
 async Task Scan(){refresh.IsEnabled=false;report.Text="Scanning Windows devices and bundled encoder...";
 try{
 var devices=await BroadcastProbe("powershell.exe","-NoProfile","-NonInteractive","-Command","Get-PnpDevice -PresentOnly | Where-Object {$_.FriendlyName -match 'DeckLink|Blackmagic|AJA|KONA|Corvid|SDI|UltraStudio'} | Select-Object Status,Class,FriendlyName | Format-Table -AutoSize | Out-String");
 var outputs=await BroadcastProbe(ffmpeg,"-hide_banner","-devices");
 var deck=System.Text.RegularExpressions.Regex.IsMatch(outputs,@"(?im)^\s*[D ]E\s+decklink\b");
 report.Text="WINDOWS DEVICE MATCHES\n"+(string.IsNullOrWhiteSpace(devices)?"No matching device reported.":devices)+"\nFFMPEG DEVICE CAPABILITIES\n"+outputs+"\nSDI OUTPUT\n"+(deck?"DeckLink output backend reported. Hardware and driver validation still required.":"Bundled encoder does not report DeckLink output support. Dedicated SDI output is not available through this encoder.")+"\nAJA device discovery does not establish AJA output support.";
 }catch(Exception ex){report.Text=ex.Message;}finally{refresh.IsEnabled=true;}}
 refresh.Click+=async (_,_)=>await Scan();w.Loaded+=async (_,_)=>await Scan();w.ShowDialog();
 }
}
