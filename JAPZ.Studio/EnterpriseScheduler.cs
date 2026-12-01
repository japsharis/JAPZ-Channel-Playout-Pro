using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace JAPZ.Studio;
public partial class MainWindow {
 void EnterpriseScheduler_Click(object sender,RoutedEventArgs e){
  var panel=new DockPanel{Background=new SolidColorBrush(Color.FromRgb(25,28,34)),Margin=new Thickness(12)};
  var toolbar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8)};
  var channel=new ComboBox{Width=210,ItemsSource=profiles,SelectedItem=selected};
  var date=new DatePicker{SelectedDate=DateTime.Today,Width=150};
  var grid=new DataGrid{AutoGenerateColumns=true,CanUserAddRows=false,IsReadOnly=true,Margin=new Thickness(8)};
  var edit=new Button{Content="EDIT SELECTED CHANNEL SCHEDULE",Padding=new Thickness(12)};
  var all=new CheckBox{Content="All dates",Foreground=Brushes.White,Margin=new Thickness(12),VerticalAlignment=VerticalAlignment.Center};
  void Refresh(){
   if(channel.SelectedItem is not ChannelProfile c)return;
   var day=date.SelectedDate??DateTime.Today;
   grid.ItemsSource=c.Schedule.Where(x=>all.IsChecked==true||(x.Date.HasValue?x.Date.Value.Date==day.Date:string.Equals(x.Day,"Daily",StringComparison.OrdinalIgnoreCase)||string.Equals(x.Day,day.DayOfWeek.ToString(),StringComparison.OrdinalIgnoreCase))).OrderBy(x=>x.Time).Select(x=>new{Start=x.Time,Event=x.Type,Date=x.Date?.ToString("yyyy-MM-dd")??x.Day,Media=x.Value,Seconds=x.Duration,Repeats=x.Repeat}).ToArray();
  }
  var w=new Window{Title="JAPZ V5 | Programme Scheduler",Width=1200,Height=720,Owner=this,Content=panel};
  edit.Click+=(_,_)=>{Channels.SelectedItem=channel.SelectedItem;w.Close();};
  channel.SelectionChanged+=(_,_)=>Refresh();date.SelectedDateChanged+=(_,_)=>Refresh();all.Checked+=(_,_)=>Refresh();all.Unchecked+=(_,_)=>Refresh();
  toolbar.Children.Add(channel);toolbar.Children.Add(date);toolbar.Children.Add(all);toolbar.Children.Add(edit);DockPanel.SetDock(toolbar,Dock.Top);panel.Children.Add(toolbar);panel.Children.Add(grid);Refresh();w.Show();
 }
}
