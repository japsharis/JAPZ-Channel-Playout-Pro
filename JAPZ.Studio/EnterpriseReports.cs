using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 string PlaybackReportPath=>Path.Combine(directory,"playback-report.csv");
 static string Csv(string value)=>"\""+value.Replace("\"","\u0022\u0022")+"\"";
 void RecordPlayback(ChannelProfile c,string clip,TimedEvent? ev,TimeSpan duration){
  try{
   if(!File.Exists(PlaybackReportPath))File.WriteAllText(PlaybackReportPath,"Started UTC,Channel,Media,Event,Planned seconds,Status"+Environment.NewLine);
   File.AppendAllText(PlaybackReportPath,string.Join(",",Csv(DateTime.UtcNow.ToString("O")),Csv(c.Name),Csv(clip),Csv(ev?.Type??"Programme"),duration.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),"Encoder started")+Environment.NewLine);
  }catch(Exception ex){Log("Playback report: "+ex.Message);}
 }
 void ExportCommercials_Click(object sender,RoutedEventArgs e){
 if(!File.Exists(PlaybackReportPath)){MessageBox.Show("No playback records yet.");return;}
 var dialog=new SaveFileDialog{Filter="CSV report|*.csv",FileName="JAPZ-commercials-"+DateTime.Now.ToString("yyyyMMdd")+".csv"};
 if(dialog.ShowDialog()!=true)return;
 try{using var writer=new StreamWriter(dialog.FileName);writer.WriteLine("Started UTC,Channel,Media,Event,Planned seconds,Status");foreach(var line in File.ReadLines(PlaybackReportPath)){if(line.Contains(",\"Video advertisement\","))writer.WriteLine(line);}MessageBox.Show("Commercial start report exported.");}catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 void ExportPlayback_Click(object sender,RoutedEventArgs e){
  if(!File.Exists(PlaybackReportPath)){MessageBox.Show("No playback records yet.");return;}
  var dialog=new SaveFileDialog{Filter="CSV report|*.csv",FileName="JAPZ-playback-"+DateTime.Now.ToString("yyyyMMdd")+".csv"};
  if(dialog.ShowDialog()==true)try{File.Copy(PlaybackReportPath,dialog.FileName,true);MessageBox.Show("Playback report exported.");}catch(Exception ex){MessageBox.Show(ex.Message);}
 }
}
