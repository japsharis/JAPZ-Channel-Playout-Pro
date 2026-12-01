using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 DispatcherTimer? enterpriseBackupTimer;
 void EnableEnterpriseBackup(){
  enterpriseBackupTimer=new DispatcherTimer{Interval=TimeSpan.FromHours(1)};
  enterpriseBackupTimer.Tick+=(_,_)=>{try{WriteEnterpriseBackup();}catch(Exception ex){Log("Automatic backup failed: "+ex.Message);}};
  enterpriseBackupTimer.Start();
 }
 void WriteEnterpriseBackup(){
  SaveData();
  var source=Path.Combine(directory,"channels.json");
  if(!File.Exists(source))throw new IOException("Channel configuration missing.");
  var folder=Path.Combine(directory,"AutomaticBackups");Directory.CreateDirectory(folder);
  var target=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
  File.Copy(source,target,false);
  foreach(var old in new DirectoryInfo(folder).GetFiles("*.json").OrderByDescending(f=>f.CreationTimeUtc).Skip(168))old.Delete();
 }
 void EnterpriseBackup_Click(object sender,RoutedEventArgs e){
  try{WriteEnterpriseBackup();MessageBox.Show("Configuration backup saved to "+Path.Combine(directory,"AutomaticBackups"));}catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 void EnterpriseEpg_Click(object sender,RoutedEventArgs e){
  var dialog=new SaveFileDialog{Filter="XMLTV guide|*.xml",FileName="japz-guide.xml"};
  if(dialog.ShowDialog()!=true)return;
  try{
   var root=new XElement("tv",new XAttribute("generator-info-name","JAPZ V5 estimated rundown"));
   string Stamp(DateTimeOffset t)=>t.ToUniversalTime().ToString("yyyyMMddHHmmss",CultureInfo.InvariantCulture)+" +0000";
   for(int i=0;i<profiles.Count;i++){
    var c=profiles[i];var id="japz."+i;
    root.Add(new XElement("channel",new XAttribute("id",id),new XElement("display-name",c.Name)));
    var start=DateTimeOffset.Now;
    foreach(var f in c.Files){var duration=DurationOf(f);if(duration<=TimeSpan.Zero)continue;var stop=start+duration;
     root.Add(new XElement("programme",new XAttribute("channel",id),new XAttribute("start",Stamp(start)),new XAttribute("stop",Stamp(stop)),new XElement("title",Path.GetFileNameWithoutExtension(f))));start=stop;}
   }
   new XDocument(root).Save(dialog.FileName);MessageBox.Show("Estimated playlist XMLTV exported. Timed interruptions are not included.");
  }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
}
