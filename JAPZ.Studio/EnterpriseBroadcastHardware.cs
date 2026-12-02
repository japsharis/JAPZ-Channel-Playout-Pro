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
 void DeckLinkCompatibility_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure())return;
 var panel=new StackPanel{Margin=new Thickness(16)};
 var result=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,Height=300,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};panel.Children.Add(result);
 var w=new Window{Owner=this,Title="JAPZ | DeckLink output compatibility",Width=740,SizeToContent=SizeToContent.Height,Content=panel};
 w.Loaded+=async (_,_)=>{try{
 result.Text="Checking encoder backend...";
 var devices=await BroadcastProbe(ffmpeg,"-hide_banner","-devices");
 if(!System.Text.RegularExpressions.Regex.IsMatch(devices,@"(?im)^\s*[D ]E\s+decklink\b")){result.Text="DeckLink output is not supported by the bundled FFmpeg build. An SDK-enabled FFmpeg build and compatible Desktop Video driver are required. Existing channel output is unchanged.";return;}
 var sinks=await BroadcastProbe(ffmpeg,"-hide_banner","-sinks","decklink");
 var help=await BroadcastProbe(ffmpeg,"-hide_banner","-h","muxer=decklink");
 result.Text="DECKLINK OUTPUT DEVICES\n"+sinks+"\nOUTPUT OPTIONS\n"+help+"\nDiagnostic only: no physical signal is transmitted.";
 }catch(Exception ex){result.Text=ex.Message;}};
 w.ShowDialog();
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
