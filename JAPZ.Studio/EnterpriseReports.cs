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
 void RecordCommercialEnd(ChannelProfile c,ChannelRun r,string outcome){
 if(r.ActiveEvent?.Type!="Video advertisement")return;
 try{
 var path=Path.Combine(directory,"commercial-outcomes.csv");
 if(!File.Exists(path))File.WriteAllText(path,"Ended UTC,Channel,Media,Elapsed seconds,Outcome"+Environment.NewLine);
 File.AppendAllText(path,string.Join(",",Csv(DateTime.UtcNow.ToString("O")),Csv(c.Name),Csv(r.Clip),Math.Max(0,(DateTime.Now-r.Started).TotalSeconds).ToString("F2",System.Globalization.CultureInfo.InvariantCulture),Csv(outcome))+Environment.NewLine);
 }catch(Exception ex){Log("Commercial outcome report: "+ex.Message);}
 }
 void ExportCommercialOutcomes_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var path=Path.Combine(directory,"commercial-outcomes.csv");
 if(!File.Exists(path)){MessageBox.Show("No commercial outcomes recorded yet.");return;}
 var dialog=new SaveFileDialog{Filter="CSV report|*.csv",FileName="JAPZ-commercial-outcomes-"+DateTime.Now.ToString("yyyyMMdd")+".csv"};
 if(dialog.ShowDialog()==true)try{File.Copy(path,dialog.FileName,true);}catch(Exception ex){MessageBox.Show(ex.Message);}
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
