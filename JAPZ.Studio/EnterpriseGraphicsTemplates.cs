using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace JAPZ.Studio;
public partial class MainWindow {
 public sealed class GraphicsTemplate {
 public int Version {get;set;}=1;
 public string LogoGeometry {get;set;}="1098,22,160";
 public double LogoOpacity {get;set;}=1;
 public string TickerStyle {get;set;}="30,90";
 public string TickerColors {get;set;}="white,black@0.7";
 public bool Reverse {get;set;}
 public string Font {get;set;}="arial.ttf";
 public string LowerThirdStyle {get;set;}="Classic";
 public int LowerThirdSeconds {get;set;}=10;
 public bool LowerThirdAnimated {get;set;}=true;
 public string LGeometry {get;set;}="320,0,960,540";
 }
 void CustomGraphicsTemplates_Click(object sender,RoutedEventArgs e){
 if(!CanConfigure()||selected==null)return;var c=selected;
 var folder=Path.Combine(directory,"GraphicsTemplates");Directory.CreateDirectory(folder);
 var panel=new StackPanel{Margin=new Thickness(16)};
 panel.Children.Add(new TextBlock{Text="Save or import graphics styling only. Media, logo files, captions and output destinations are not included.",TextWrapping=TextWrapping.Wrap});
 var w=new Window{Owner=this,Title="JAPZ | Custom graphics templates",Width=480,SizeToContent=SizeToContent.Height,Content=panel};
 var save=new Button{Content="EXPORT CURRENT STYLE",Margin=new Thickness(0,12,0,6)};panel.Children.Add(save);
 var load=new Button{Content="IMPORT AND APPLY STYLE"};panel.Children.Add(load);
 save.Click+=(_,_)=>{try{
 var d=new SaveFileDialog{InitialDirectory=folder,Filter="JAPZ graphics template|*.json",FileName="graphics-template.json"};if(d.ShowDialog()!=true)return;
 var t=new GraphicsTemplate{LogoGeometry=c.LogoGeometry,LogoOpacity=c.LogoOpacity,TickerStyle=c.TickerStyle,TickerColors=c.TickerColors,Reverse=c.Reverse,Font=c.Font,LowerThirdStyle=c.LowerThirdStyle,LowerThirdSeconds=c.LowerThirdSeconds,LowerThirdAnimated=c.LowerThirdAnimated,LGeometry=c.LGeometry};
 File.WriteAllText(d.FileName,JsonSerializer.Serialize(t,new JsonSerializerOptions{WriteIndented=true}));MessageBox.Show("Template exported.");
 }catch(Exception ex){MessageBox.Show(ex.Message);}};
 load.Click+=(_,_)=>{try{
 var d=new OpenFileDialog{InitialDirectory=folder,Filter="JAPZ graphics template|*.json"};if(d.ShowDialog()!=true)return;
 if(new FileInfo(d.FileName).Length>32768)throw new Exception("Template too large.");
 var t=JsonSerializer.Deserialize<GraphicsTemplate>(File.ReadAllText(d.FileName))??throw new Exception("Invalid template.");
 bool ValidNumbers(string v,int count,int max)=>v!=null&&v.Split(',').Length==count&&v.Split(',').All(x=>int.TryParse(x,out var n)&&n>=0&&n<=max);
 if(t.Version!=1||!ValidNumbers(t.LogoGeometry,3,1280)||!ValidNumbers(t.LGeometry,4,1280)||!ValidNumbers(t.TickerStyle,2,500)||!double.IsFinite(t.LogoOpacity)||t.LogoOpacity<0||t.LogoOpacity>1||t.LowerThirdSeconds<3||t.LowerThirdSeconds>120||t.Font==null||t.Font!=Path.GetFileName(t.Font)||t.TickerColors==null||!System.Text.RegularExpressions.Regex.IsMatch(t.TickerColors,@"^[a-zA-Z0-9@.,]+$")||t.TickerColors.Split(',').Length!=2||!new[]{"Classic","News Red","Sports Blue","Gold Premium","Minimal"}.Contains(t.LowerThirdStyle))throw new Exception("Invalid graphics template settings.");
 if(MessageBox.Show("Replace current channel graphics styling?","Apply template",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 c.LogoGeometry=LogoGeometry.Text=t.LogoGeometry;c.LogoOpacity=t.LogoOpacity;LogoOpacity.Text=t.LogoOpacity.ToString(CultureInfo.InvariantCulture);c.TickerStyle=TickerStyle.Text=t.TickerStyle;c.TickerColors=TickerColors.Text=t.TickerColors;c.Reverse=t.Reverse;TickerReverse.IsChecked=t.Reverse;c.Font=TickerFont.Text=t.Font;c.LGeometry=LGeometry.Text=t.LGeometry;c.LowerThirdStyle=t.LowerThirdStyle;c.LowerThirdSeconds=t.LowerThirdSeconds;c.LowerThirdAnimated=t.LowerThirdAnimated;
 SaveData();Log(c.Name+" imported graphics template");Diagnostic.Text="Template saved for next encoder launch.";w.Close();
 }catch(Exception ex){MessageBox.Show(ex.Message);}};w.ShowDialog();
 }
}
