using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 void ProgrammeOutcomes_Click(object sender,RoutedEventArgs e){
 if(enterpriseUser?.Role!="Master")return;
 var path=Path.Combine(directory,"programme-outcomes.csv");
 var panel=new DockPanel{Margin=new Thickness(16)};
 var tools=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(tools,Dock.Top);panel.Children.Add(tools);
 var search=new TextBox{Width=220,Margin=new Thickness(0,0,8,8)};tools.Children.Add(search);
 var from=new DatePicker{Width=125,SelectedDate=DateTime.Today.AddDays(-30)};tools.Children.Add(from);var to=new DatePicker{Width=125,SelectedDate=DateTime.Today};tools.Children.Add(to);var outcome=new ComboBox{Width=180,ItemsSource=new[]{"All outcomes","Start observed","Boundary passed","Transition not observed","Interrupted","Encoder batch completed","Encoder failed","Unknown"},SelectedIndex=0};tools.Children.Add(outcome);
 var refresh=new Button{Content="Refresh"};tools.Children.Add(refresh);
 var export=new Button{Content="Export full CSV"};tools.Children.Add(export);
 var count=new TextBlock{Margin=new Thickness(0,8,0,8)};DockPanel.SetDock(count,Dock.Top);panel.Children.Add(count);
 var report=new TextBox{IsReadOnly=true,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};panel.Children.Add(report);
 void Load(){try{var rows=File.Exists(path)?File.ReadLines(path).Skip(1).Where(x=>{var first=x.IndexOf(',');if(first<0||!DateTimeOffset.TryParse(x.Substring(0,first).Trim('"'),out var utc))return false;var day=utc.LocalDateTime.Date;return (!from.SelectedDate.HasValue||day>=from.SelectedDate.Value.Date)&&(!to.SelectedDate.HasValue||day<=to.SelectedDate.Value.Date)&& (outcome.SelectedIndex==0||x.Contains(","+"\""+outcome.SelectedItem+"\""+","))&&x.Contains(search.Text,StringComparison.OrdinalIgnoreCase);}).TakeLast(2000).ToArray():Array.Empty<string>();report.Text=string.Join(Environment.NewLine,rows);count.Text=$"{rows.Length} matching recent records (maximum 2000). Encoder observations, not proof of reception.";}catch(Exception ex){count.Text=ex.Message;}}
 from.SelectedDateChanged+=(_,_)=>Load();to.SelectedDateChanged+=(_,_)=>Load();outcome.SelectionChanged+=(_,_)=>Load();search.TextChanged+=(_,_)=>Load();refresh.Click+=(_,_)=>Load();
 export.Click+=(_,_)=>{try{if(!File.Exists(path)){MessageBox.Show("No programme outcomes recorded.");return;}var save=new SaveFileDialog{Filter="CSV report|*.csv",FileName="programme-outcomes.csv"};if(save.ShowDialog()==true)File.Copy(path,save.FileName,true);}catch(Exception ex){MessageBox.Show(ex.Message);}};
 Load();new Window{Owner=this,Title="JAPZ | Programme outcomes",Width=1000,Height=600,Content=panel}.ShowDialog();
 }
}
