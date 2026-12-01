using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 string StartupMarker=>Path.Combine(directory,"resume-on-login");
 void EnterpriseStartup_Click(object sender,RoutedEventArgs e){if(enterpriseUser?.Role!="Master"){System.Windows.MessageBox.Show("Master access required.");return;}
  try{
   using var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
   if(File.Exists(StartupMarker)){key.DeleteValue("JAPZStudioV5",false);File.Delete(StartupMarker);MessageBox.Show("Automatic startup disabled.");}
   else{var exe=Environment.ProcessPath??throw new InvalidOperationException("Executable path unavailable");key.SetValue("JAPZStudioV5","\""+exe+"\" --resume");File.WriteAllText(StartupMarker,"enabled");MessageBox.Show("Automatic startup enabled after Windows user sign-in.");}
  }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 void ResumeEnterpriseChannels(){
  if(!Environment.GetCommandLineArgs().Contains("--resume")||!File.Exists(StartupMarker))return;
  try{
   var path=Path.Combine(directory,"active-channels.txt");if(!File.Exists(path))return;
   foreach(var line in File.ReadAllLines(path)){
    if(!int.TryParse(line,out int i)||i<0||i>=profiles.Count)continue;
    var c=profiles[i];if(c.Files.Count==0||running.ContainsKey(c))continue;
    var r=new ChannelRun();try{Launch(c,r);running[c]=r;}catch(Exception ex){EndRun(r);Log("Startup recovery: "+ex.Message);}
   }
   UpdateStatus();
  }catch(Exception ex){Log("Startup recovery: "+ex.Message);}
 }
 void SaveEnterpriseActiveChannels(){
  try{File.WriteAllLines(Path.Combine(directory,"active-channels.txt"),running.Keys.Select(c=>profiles.IndexOf(c).ToString()));}catch(Exception ex){Log("Active channel checkpoint: "+ex.Message);}
 }
}
