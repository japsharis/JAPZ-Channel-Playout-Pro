using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;
namespace JAPZ.Studio;
public partial class MainWindow {
 record CommercialOutcome(DateTime EndedUtc,string Channel,string Media,double Seconds,string Outcome);
 static string[] ParseCommercialCsv(string line){
 var fields=new List<string>();var value=new System.Text.StringBuilder();bool quoted=false;
 for(int i=0;i<line.Length;i++){char ch=line[i];if(ch=='"'){if(quoted&&i+1<line.Length&&line[i+1]=='"'){value.Append(ch);i++;}else quoted=!quoted;}else if(ch==','&&!quoted){fields.Add(value.ToString());value.Clear();}else value.Append(ch);}
 fields.Add(value.ToString());return fields.ToArray();
 }
 void CommercialDashboard_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
 var panel=new DockPanel{Margin=new Thickness(16)};
 var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Top);panel.Children.Add(controls);
 var from=new DatePicker{SelectedDate=DateTime.Today.AddDays(-30),Width=140};var to=new DatePicker{SelectedDate=DateTime.Today,Width=140};
 var channel=new ComboBox{Width=180,Margin=new Thickness(8,0,8,0)};
 var summary=new TextBlock{FontSize=18,Margin=new Thickness(0,12,0,12),TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(summary,Dock.Top);panel.Children.Add(summary);
 var grid=new DataGrid{IsReadOnly=true,AutoGenerateColumns=true,CanUserAddRows=false};panel.Children.Add(grid);
 controls.Children.Add(new TextBlock{Text="From (local) "});controls.Children.Add(from);controls.Children.Add(new TextBlock{Text=" To "});controls.Children.Add(to);controls.Children.Add(channel);
 var refresh=new Button{Content="REFRESH"};controls.Children.Add(refresh);
 void Update(){
 try{
 var path=Path.Combine(directory,"commercial-outcomes.csv");var records=new List<CommercialOutcome>();
 if(File.Exists(path))foreach(var line in File.ReadLines(path).Skip(1)){var f=ParseCommercialCsv(line);if(f.Length==5&&DateTime.TryParse(f[0],CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var date)&&double.TryParse(f[3],NumberStyles.Float,CultureInfo.InvariantCulture,out var seconds))records.Add(new(date.ToUniversalTime(),f[1],f[2],seconds,f[4]));}
 var previous=channel.SelectedItem as string;channel.ItemsSource=new[]{"All channels"}.Concat(records.Select(x=>x.Channel).Distinct().OrderBy(x=>x)).ToArray();channel.SelectedItem=previous??"All channels";if(channel.SelectedIndex<0)channel.SelectedIndex=0;
 var rows=records.Where(x=>(from.SelectedDate==null||x.EndedUtc.ToLocalTime().Date>=from.SelectedDate.Value.Date)&&(to.SelectedDate==null||x.EndedUtc.ToLocalTime().Date<=to.SelectedDate.Value.Date)&&(channel.SelectedIndex==0||x.Channel==(string)channel.SelectedItem)).OrderByDescending(x=>x.EndedUtc).ToArray();
 var completed=rows.Count(x=>x.Outcome=="Encoder completed");var failed=rows.Count(x=>x.Outcome=="Encoder failed");var interrupted=rows.Count(x=>x.Outcome=="Interrupted"||x.Outcome=="Operator stopped");
 summary.Text=$"Records: {rows.Length}  |  Completed: {completed}  |  Failed: {failed}  |  Interrupted/stopped: {interrupted}  |  Completion rate: {(rows.Length==0?0:100.0*completed/rows.Length):F1}%";
 grid.ItemsSource=rows;
 }catch(Exception ex){summary.Text=ex.Message;}
 }
 refresh.Click+=(_,_)=>Update();Update();new Window{Owner=this,Title="JAPZ V5 | Commercial performance",Width=1050,Height=650,Content=panel}.ShowDialog();
 }
}
